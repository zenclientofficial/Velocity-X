using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;

namespace VelocityX.Vehicle
{
    /// <summary>Builds a fully configured VehicleController from a VehicleConfig at runtime.</summary>
    public static class VehicleFactory
    {
        public static VehicleController Create(VehicleConfig config, Vector3 position, Quaternion rotation, bool isPlayer)
        {
            if (config == null) return null;
            var go = new GameObject("VX_" + config.DisplayName.Replace(" ", "_"));
            go.transform.SetPositionAndRotation(position, rotation);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = config.Mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.useGravity = true;

            var body = go.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, config.WheelRadius + config.BodyHeight * 0.5f, 0f);
            body.size = new Vector3(config.BodyWidth * 0.96f, config.BodyHeight * 0.72f, config.BodyLength * 0.95f);

            var colliders = new WheelCollider[VehiclePhysics.WheelCount];
            var colliderTransforms = new Transform[VehiclePhysics.WheelCount];
            float halfTrack = config.TrackWidth * 0.5f;
            float halfWheelbase = config.Wheelbase * 0.5f;
            Vector3[] local =
            {
                new(-halfTrack, config.WheelRadius, halfWheelbase),
                new( halfTrack, config.WheelRadius, halfWheelbase),
                new(-halfTrack, config.WheelRadius, -halfWheelbase),
                new( halfTrack, config.WheelRadius, -halfWheelbase)
            };
            for (int i = 0; i < VehiclePhysics.WheelCount; i++)
            {
                var wheelGo = new GameObject("WheelCollider_" + i);
                wheelGo.transform.SetParent(go.transform, false);
                wheelGo.transform.localPosition = local[i];
                var wc = wheelGo.AddComponent<WheelCollider>();
                wc.radius = config.WheelRadius;
                wc.width = config.WheelWidth;
                colliders[i] = wc;
                colliderTransforms[i] = wheelGo.transform;
            }

            var controller = go.AddComponent<VehicleController>();
            controller.AttachParts(rb, colliders, colliderTransforms);

            var state = ServiceLocator.Get<SaveManager>() != null
                ? ServiceLocator.Get<GarageManager>()?.GetState(config.CarId)
                : new CarOwnedState { CarId = config.CarId, Owned = true, Upgrades = new int[4] };
            controller.Initialize(config, state, isPlayer);
            return controller;
        }
    }
}
