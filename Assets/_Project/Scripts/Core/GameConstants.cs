using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Central immutable constants shared by runtime systems and editor validators.
    /// Layer indices match ProjectSettings/TagManager.asset.
    /// </summary>
    public static class GameConstants
    {
        public const string GameName = "VELOCITY X";
        public const string Version = "1.0.0";

        // Layers (0..31)
        public const int LayerDefault = 0;
        public const int LayerTransparentFx = 1;
        public const int LayerIgnoreRaycast = 2;
        public const int LayerGround = 8;
        public const int LayerRoad = 9;
        public const int LayerVehicle = 10;
        public const int LayerTraffic = 11;
        public const int LayerProp = 12;
        public const int LayerTrigger = 13;
        public const int LayerFx = 14;
        public const int LayerWater = 15;

        public const string TagPlayer = "Player";
        public const string TagVehicle = "Vehicle";
        public const string TagTraffic = "Traffic";
        public const string TagGround = "Ground";
        public const string TagRoad = "Road";
        public const string TagCheckpoint = "Checkpoint";
        public const string TagActivity = "Activity";
        public const string TagChunk = "Chunk";

        // World
        public const float ChunkSize = 160f;
        public const int ChunkRadius = 2;              // 5x5 active chunks
        public const int StreamingRadius = 3;          // 7x7 loaded scene cells
        public const float FloatingOriginThreshold = 4000f;
        public const float WorldHalfExtent = 7680f;
        public const int WorldSeed = 20260417;

        // Physics
        public const float FixedDelta = 1f / 60f;
        public const float Gravity = -22f;             // arcade-sim hybrid, heavier feel
        public const int MaxFixedSteps = 4;
        public const float GroundRayLength = 3.2f;

        // Rewind
        public const float RewindDuration = 6f;
        public const int RewindSampleHz = 30;
        public const int RewindMaxFrames = (int)(RewindDuration * RewindSampleHz);

        // Save
        public const string SaveFileName = "velocity_x_profile.dat";
        public const string BackupFileName = "velocity_x_profile.bak";
        public const int SaveVersion = 3;

        // Scene names (EditorBuildSettings order)
        public const string SceneBoot = "Boot";
        public const string SceneMainMenu = "MainMenu";
        public const string SceneWorldCore = "World_Core";
        public const string SceneChunk01 = "World_Chunk_01";
        public const string SceneChunk02 = "World_Chunk_02";
        public const string SceneGarage = "Garage";

        public static readonly int VehicleLayerMask = (1 << LayerGround) | (1 << LayerRoad) |
                                                      (1 << LayerVehicle) | (1 << LayerTraffic) |
                                                      (1 << LayerProp);
        public static readonly int GroundLayerMask = (1 << LayerGround) | (1 << LayerRoad);
        public static readonly int SurfaceLayerMask = (1 << LayerGround) | (1 << LayerRoad) |
                                                      (1 << LayerProp);

        public static string ScenePath(string sceneName) => $"Assets/_Project/Scenes/{sceneName}.unity";
    }
}
