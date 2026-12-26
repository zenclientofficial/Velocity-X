using UnityEngine;

namespace VelocityX.Races
{
    public enum RaceEventType : byte
    {
        Sprint = 0,
        Circuit = 1,
        TimeTrial = 2,
        DriftZone = 3,
        SpeedTrap = 4,
        DangerSign = 5
    }

    [CreateAssetMenu(fileName = "RaceEvent", menuName = "VelocityX/Race Event")]
    public sealed class RaceEventConfig : ScriptableObject
    {
        public string EventId = "highway_sprint";
        public string DisplayName = "Coastal Sprint";
        public string Description = "Point-to-point highway run";
        public RaceEventType Type = RaceEventType.Sprint;
        public int SegmentIndex;
        public float StartT = 0.05f;
        public float EndT = 0.55f;
        public int Laps = 1;
        public float TimeLimit = 180f;
        public float TargetScore = 12000f;
        public int RewardCurrency = 6500;
        public int RewardXP = 900;
        public int RewardReputation = 60;
        public int RequiredCarClass;
        public float WeatherOverride = -1f;   // -1 = current weather
        public float TimeOfDayOverride = -1f; // -1 = current time
        public bool EnableAI = true;
        public int AIRacerCount = 3;
    }
}
