using System;
using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Save
{
    [Serializable]
    public sealed class GameSettings
    {
        public int QualityTier = 4;          // Auto
        public float MasterVolume = 0.85f;
        public float SfxVolume = 0.9f;
        public float MusicVolume = 0.45f;
        public float EngineVolume = 0.8f;
        public float SteeringSensitivity = 1f;
        public bool TiltSteering;
        public bool InvertTilt;
        public bool ShowTelemetry;
        public bool ABS = true;
        public bool TCS = true;
        public bool ESP = true;
        public bool AutoTransmission = true;
        public bool Vibration = true;
        public int CameraMode;
    }

    [Serializable]
    public sealed class CarOwnedState
    {
        public int CarId;
        public bool Owned;
        public int[] Upgrades = new int[4];  // Engine, Tires, Nitro, Suspension
        public int PaintIndex;
        public int LiveryIndex;
    }

    [Serializable]
    public sealed class EventRecord
    {
        public string EventId;
        public float BestTime;
        public float BestScore;
        public int Completions;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public int Version = GameConstants.SaveVersion;
        public int Currency = 25000;
        public int XP;
        public int Reputation;
        public int SelectedCar;
        public List<CarOwnedState> Cars = new List<CarOwnedState>();
        public List<EventRecord> Events = new List<EventRecord>();
        public float TotalDistanceKm;
        public float TopSpeedKmh;
        public float TotalDriftScore;
        public int TotalCrashes;
        public int TiresBlown;
        public int PhotosTaken;
        public long CreatedUtc;
        public long UpdatedUtc;
        public string LastCloudSyncUtc = string.Empty;
    }
}
