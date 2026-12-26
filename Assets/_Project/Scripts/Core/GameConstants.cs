using System;

namespace VelocityX.Core
{
    /// <summary>
    /// Single source of truth for project-wide tags, physics layers, chunk geometry,
    /// Android target settings, and memory/frame-time budgets.
    /// Zero allocations; safe for runtime, Editor validators, and EditMode tests.
    /// </summary>
    public static class GameConstants
    {
        public const string ProjectName = "VELOCITY X";
        public const string ApplicationIdentifier = "com.velocityx.racing";
        public const string BundleVersion = "0.1.0";
        public const int AndroidMinSdkVersion = 26; // Android 8.0 (Oreo) - broad Vulkan + GLES3 stability
        public const int AndroidTargetSdkVersion = 35; // Google Play API 35 compliance
        public const int SaveSchemaVersion = 1;

        // Open-World Chunk Streaming Geometry (meters)
        public const float ChunkSizeMeters = 512f;
        public const int ChunkLoadRadius = 1; // 3x3 active neighborhood
        public const int ChunkUnloadRadius = 2; // Hysteresis prevents thrashing on borders
        public const float FloatingOriginThresholdMeters = 1024f;

        // Android Performance Targets
        public const int TargetFrameRateMidHigh = 60;
        public const int TargetFrameRateLow = 30;
        public const float FixedTimestepSeconds = 1f / 60f; // Aligned with 60 FPS vehicle physics
        public const float MaxAllowedTimestepSeconds = 0.05f; // Clamp spiral-of-death at 20 Hz min
        public const float TargetFrameBudgetMs = 16.67f;
        public const float LowTierFrameBudgetMs = 33.33f;

        // Physics Layer Indices (slots 0..7 are reserved by Unity)
        public static class Layers
        {
            public const int Default = 0;
            public const int TransparentFX = 1;
            public const int IgnoreRaycast = 2;
            public const int Water = 4;
            public const int UI = 5;

            public const int Road = 8;
            public const int OffroadTerrain = 9;
            public const int PlayerVehicle = 10;
            public const int TrafficVehicle = 11;
            public const int AIRacer = 12;
            public const int Barrier = 13;
            public const int Checkpoint = 14;
            public const int EnvironmentStatic = 15;
            public const int DynamicProp = 16;
            public const int WheelRaycastIgnore = 17;
            public const int TriggerZone = 18;
            public const int ReflectionProxy = 19;

            public const string RoadName = "Road";
            public const string OffroadTerrainName = "OffroadTerrain";
            public const string PlayerVehicleName = "PlayerVehicle";
            public const string TrafficVehicleName = "TrafficVehicle";
            public const string AIRacerName = "AIRacer";
            public const string BarrierName = "Barrier";
            public const string CheckpointName = "Checkpoint";
            public const string EnvironmentStaticName = "EnvironmentStatic";
            public const string DynamicPropName = "DynamicProp";
            public const string WheelRaycastIgnoreName = "WheelRaycastIgnore";
            public const string TriggerZoneName = "TriggerZone";
            public const string ReflectionProxyName = "ReflectionProxy";

            /// <summary>Ordered custom layer definitions used by ProjectBootstrapValidator.</summary>
            public static readonly (int Index, string Name)[] CustomLayers =
            {
                (Road, RoadName),
                (OffroadTerrain, OffroadTerrainName),
                (PlayerVehicle, PlayerVehicleName),
                (TrafficVehicle, TrafficVehicleName),
                (AIRacer, AIRacerName),
                (Barrier, BarrierName),
                (Checkpoint, CheckpointName),
                (EnvironmentStatic, EnvironmentStaticName),
                (DynamicProp, DynamicPropName),
                (WheelRaycastIgnore, WheelRaycastIgnoreName),
                (TriggerZone, TriggerZoneName),
                (ReflectionProxy, ReflectionProxyName)
            };

            public static int GroundSurfaceMask =>
                (1 << Road) | (1 << OffroadTerrain) | (1 << EnvironmentStatic);

            public static int VehicleMask =>
                (1 << PlayerVehicle) | (1 << TrafficVehicle) | (1 << AIRacer);
        }

        public static class Tags
        {
            public const string PlayerCar = "PlayerCar";
            public const string TrafficCar = "TrafficCar";
            public const string AIRacer = "AIRacer";
            public const string Checkpoint = "Checkpoint";
            public const string SurfaceAsphalt = "Surface_Asphalt";
            public const string SurfaceDirt = "Surface_Dirt";
            public const string SurfaceGravel = "Surface_Gravel";
            public const string SurfaceWet = "Surface_Wet";
            public const string SurfaceRumble = "Surface_Rumble";
            public const string SpeedTrap = "SpeedTrap";
            public const string DriftZone = "DriftZone";
            public const string WorldChunkRoot = "WorldChunkRoot";

            public static readonly string[] RequiredTags =
            {
                PlayerCar,
                TrafficCar,
                AIRacer,
                Checkpoint,
                SurfaceAsphalt,
                SurfaceDirt,
                SurfaceGravel,
                SurfaceWet,
                SurfaceRumble,
                SpeedTrap,
                DriftZone,
                WorldChunkRoot
            };
        }

        public static class Scenes
        {
            public const string Boot = "Boot";
            public const string MainMenu = "MainMenu";
            public const string WorldCore = "World_Core";
            public const string WorldChunk01 = "World_Chunk_01";
            public const string WorldChunk02 = "World_Chunk_02";
            public const string Garage = "Garage";

            public const string ScenesFolder = "Assets/_Project/Scenes";

            /// <summary>Build order required for seamless boot -> menu -> additive open world.</summary>
            public static readonly string[] BuildOrder =
            {
                ScenesFolder + "/" + Boot + ".unity",
                ScenesFolder + "/" + MainMenu + ".unity",
                ScenesFolder + "/" + WorldCore + ".unity",
                ScenesFolder + "/" + WorldChunk01 + ".unity",
                ScenesFolder + "/" + WorldChunk02 + ".unity",
                ScenesFolder + "/" + Garage + ".unity"
            };
        }

        /// <summary>
        /// Authoritative physics collision pairs that MUST ignore each other for performance
        /// and deterministic mobile gameplay behavior.
        /// </summary>
        public static readonly (int LayerA, int LayerB)[] IgnoredCollisionPairs =
        {
            (Layers.Checkpoint, Layers.Checkpoint),
            (Layers.Checkpoint, Layers.Road),
            (Layers.Checkpoint, Layers.OffroadTerrain),
            (Layers.Checkpoint, Layers.Barrier),
            (Layers.Checkpoint, Layers.EnvironmentStatic),
            (Layers.Checkpoint, Layers.DynamicProp),
            (Layers.Checkpoint, Layers.TrafficVehicle),
            (Layers.Checkpoint, Layers.ReflectionProxy),

            (Layers.TriggerZone, Layers.TriggerZone),
            (Layers.TriggerZone, Layers.Road),
            (Layers.TriggerZone, Layers.OffroadTerrain),
            (Layers.TriggerZone, Layers.Barrier),
            (Layers.TriggerZone, Layers.EnvironmentStatic),
            (Layers.TriggerZone, Layers.DynamicProp),
            (Layers.TriggerZone, Layers.Checkpoint),

            (Layers.WheelRaycastIgnore, Layers.WheelRaycastIgnore),
            (Layers.WheelRaycastIgnore, Layers.Road),
            (Layers.WheelRaycastIgnore, Layers.OffroadTerrain),
            (Layers.WheelRaycastIgnore, Layers.PlayerVehicle),
            (Layers.WheelRaycastIgnore, Layers.TrafficVehicle),
            (Layers.WheelRaycastIgnore, Layers.AIRacer),
            (Layers.WheelRaycastIgnore, Layers.Barrier),
            (Layers.WheelRaycastIgnore, Layers.Checkpoint),
            (Layers.WheelRaycastIgnore, Layers.EnvironmentStatic),
            (Layers.WheelRaycastIgnore, Layers.DynamicProp),
            (Layers.WheelRaycastIgnore, Layers.TriggerZone),

            (Layers.ReflectionProxy, Layers.ReflectionProxy),
            (Layers.ReflectionProxy, Layers.Road),
            (Layers.ReflectionProxy, Layers.OffroadTerrain),
            (Layers.ReflectionProxy, Layers.PlayerVehicle),
            (Layers.ReflectionProxy, Layers.TrafficVehicle),
            (Layers.ReflectionProxy, Layers.AIRacer),
            (Layers.ReflectionProxy, Layers.Barrier),
            (Layers.ReflectionProxy, Layers.Checkpoint),
            (Layers.ReflectionProxy, Layers.EnvironmentStatic),
            (Layers.ReflectionProxy, Layers.DynamicProp),
            (Layers.ReflectionProxy, Layers.WheelRaycastIgnore),
            (Layers.ReflectionProxy, Layers.TriggerZone),

            // Static world layers never resolve contacts against each other
            (Layers.Road, Layers.Road),
            (Layers.Road, Layers.OffroadTerrain),
            (Layers.Road, Layers.EnvironmentStatic),
            (Layers.OffroadTerrain, Layers.OffroadTerrain),
            (Layers.OffroadTerrain, Layers.EnvironmentStatic),
            (Layers.EnvironmentStatic, Layers.EnvironmentStatic),
            (Layers.Barrier, Layers.Barrier),
            (Layers.Barrier, Layers.EnvironmentStatic),
            (Layers.Barrier, Layers.Road),
            (Layers.Barrier, Layers.OffroadTerrain)
        };

        /// <summary>Converts world X/Z coordinates to integer streaming chunk coordinates.</summary>
        public static (int ChunkX, int ChunkZ) WorldToChunkCoord(float worldX, float worldZ)
        {
            int cx = (int)Math.Floor(worldX / ChunkSizeMeters);
            int cz = (int)Math.Floor(worldZ / ChunkSizeMeters);
            return (cx, cz);
        }

        /// <summary>Checks Chebyshev grid distance to decide whether a chunk remains loaded.</summary>
        public static bool IsWithinLoadRadius(int centerX, int centerZ, int chunkX, int chunkZ, int radius = ChunkLoadRadius)
        {
            return Math.Abs(chunkX - centerX) <= radius && Math.Abs(chunkZ - centerZ) <= radius;
        }
    }
}
