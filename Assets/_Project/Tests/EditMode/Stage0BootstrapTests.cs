using System.Collections.Generic;
using NUnit.Framework;
using VelocityX.Core;

namespace VelocityX.Tests.EditMode
{
    [TestFixture]
    public class Stage0BootstrapTests
    {
        [Test]
        public void CustomLayers_AreUniqueAndOutsideUnityReservedSlots()
        {
            var seenIndices = new HashSet<int>();
            var seenNames = new HashSet<string>();

            foreach ((int index, string name) in GameConstants.Layers.CustomLayers)
            {
                Assert.GreaterOrEqual(index, 8, $"Layer {name} must not override reserved Unity slot {index}.");
                Assert.Less(index, 32, $"Layer {name} index {index} exceeds Unity 32-layer limit.");
                Assert.IsTrue(seenIndices.Add(index), $"Duplicate layer index detected: {index}");
                Assert.IsTrue(seenNames.Add(name), $"Duplicate layer name detected: {name}");
            }
        }

        [Test]
        public void RequiredTags_ContainNoDuplicatesOrBlanks()
        {
            var seen = new HashSet<string>();
            foreach (string tag in GameConstants.Tags.RequiredTags)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(tag), "Required tag cannot be null or whitespace.");
                Assert.IsTrue(seen.Add(tag), $"Duplicate required tag detected: {tag}");
            }
        }

        [Test]
        public void WorldToChunkCoord_HandlesNegativeAndPositiveCoordinates()
        {
            Assert.AreEqual((0, 0), GameConstants.WorldToChunkCoord(0f, 0f));
            Assert.AreEqual((0, 0), GameConstants.WorldToChunkCoord(511.9f, 250f));
            Assert.AreEqual((1, 0), GameConstants.WorldToChunkCoord(512f, 10f));
            Assert.AreEqual((-1, -1), GameConstants.WorldToChunkCoord(-1f, -1f));
        }

        [Test]
        public void IsWithinLoadRadius_UsesChebyshevNeighborhood()
        {
            Assert.IsTrue(GameConstants.IsWithinLoadRadius(0, 0, 1, -1));
            Assert.IsTrue(GameConstants.IsWithinLoadRadius(0, 0, 0, 0));
            Assert.IsFalse(GameConstants.IsWithinLoadRadius(0, 0, 2, 0));
            Assert.IsFalse(GameConstants.IsWithinLoadRadius(0, 0, 0, -2));
        }

        [Test]
        public void ServiceLocator_RegistersResolvesAndClears()
        {
            ServiceLocator.ClearAll();
            var sample = new DummyService { Value = 42 };
            ServiceLocator.Register(sample);

            Assert.IsTrue(ServiceLocator.TryResolve(out DummyService resolved));
            Assert.AreEqual(42, resolved.Value);

            ServiceLocator.Unregister<DummyService>();
            Assert.IsFalse(ServiceLocator.TryResolve(out DummyService _));
        }

        [Test]
        public void BuildOrder_StartsWithBootScene()
        {
            Assert.IsNotEmpty(GameConstants.Scenes.BuildOrder);
            StringAssert.EndsWith("/Boot.unity", GameConstants.Scenes.BuildOrder[0]);
        }

        private sealed class DummyService
        {
            public int Value { get; set; }
        }
    }
}
