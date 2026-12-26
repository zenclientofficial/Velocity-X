using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Deterministic day/night clock (hours 0..24). Time scale can be overridden by
    /// weather/race events; pauses cleanly with the game.
    /// </summary>
    public sealed class WorldClock : IService, ServiceLocator.ITickable
    {
        private const float DefaultDayLength = 900f; // 15 real minutes per in-game day
        public int Priority => -60;

        public float TimeOfDay { get; private set; } = 10.5f;
        public float DayLengthSeconds { get; set; } = DefaultDayLength;
        public float TimeMultiplier { get; set; } = 1f;
        public bool IsNight => TimeOfDay < 5.5f || TimeOfDay > 19.5f;
        public float SunElevation01 => Mathf.Clamp01(Mathf.Sin((TimeOfDay - 6f) / 24f * Mathf.PI * 2f) * 0.5f + 0.5f);

        public void Initialize() { }
        public void Shutdown() { }

        public void OnTick(float dt)
        {
            float hours = (dt * TimeMultiplier / DayLengthSeconds) * 24f;
            TimeOfDay = (TimeOfDay + hours) % 24f;
        }

        public void SetTimeOfDay(float hours) => TimeOfDay = Mathf.Repeat(hours, 24f);
        public void AdvanceHours(float hours) => SetTimeOfDay(TimeOfDay + hours);

        public Color SkyTint()
        {
            float sun = SunElevation01;
            Color night = new Color(0.03f, 0.05f, 0.11f, 1f);
            Color dusk = new Color(0.55f, 0.28f, 0.18f, 1f);
            Color day = new Color(0.42f, 0.62f, 0.86f, 1f);
            if (sun < 0.25f) return Color.Lerp(night, dusk, sun / 0.25f);
            return Color.Lerp(dusk, day, Mathf.Clamp01((sun - 0.25f) / 0.3f));
        }
    }
}
