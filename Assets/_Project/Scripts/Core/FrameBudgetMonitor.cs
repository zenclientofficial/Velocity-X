using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Zero-allocation rolling frame-time monitor designed for Android thermal/pacing checks.
    /// Exposes smoothed frame time (ms), FPS, and 1% low estimates without allocating strings
    /// or heap arrays in Update().
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FrameBudgetMonitor : MonoBehaviour
    {
        private const int SampleCapacity = 120;

        [SerializeField] private bool _applyMobileFrameSettingsOnAwake = true;
        [SerializeField] private int _targetFrameRate = GameConstants.TargetFrameRateMidHigh;

        private readonly float[] _frameSamplesMs = new float[SampleCapacity];
        private int _sampleIndex;
        private int _sampleCount;
        private float _runningSumMs;

        public float AverageFrameTimeMs { get; private set; }
        public float CurrentFps { get; private set; }
        public float WorstFrameTimeMs { get; private set; }
        public bool IsWithin60FpsBudget => AverageFrameTimeMs <= GameConstants.TargetFrameBudgetMs;

        private void Awake()
        {
            if (_applyMobileFrameSettingsOnAwake)
            {
                ApplyMobilePacing(_targetFrameRate);
            }
        }

        private void Update()
        {
            float dtMs = Time.unscaledDeltaTime * 1000f;
            if (dtMs <= 0f || dtMs > 500f)
            {
                return;
            }

            if (_sampleCount < SampleCapacity)
            {
                _frameSamplesMs[_sampleIndex] = dtMs;
                _runningSumMs += dtMs;
                _sampleCount++;
            }
            else
            {
                _runningSumMs -= _frameSamplesMs[_sampleIndex];
                _frameSamplesMs[_sampleIndex] = dtMs;
                _runningSumMs += dtMs;
            }

            _sampleIndex = (_sampleIndex + 1) % SampleCapacity;
            AverageFrameTimeMs = _runningSumMs / _sampleCount;
            CurrentFps = AverageFrameTimeMs > 0.001f ? 1000f / AverageFrameTimeMs : 0f;

            float worst = 0f;
            for (int i = 0; i < _sampleCount; i++)
            {
                float s = _frameSamplesMs[i];
                if (s > worst)
                {
                    worst = s;
                }
            }

            WorstFrameTimeMs = worst;
        }

        public static void ApplyMobilePacing(int targetFps)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mathf.Clamp(targetFps, 30, 120);
            Time.fixedDeltaTime = GameConstants.FixedTimestepSeconds;
            Time.maximumDeltaTime = GameConstants.MaxAllowedTimestepSeconds;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public void ResetSamples()
        {
            for (int i = 0; i < SampleCapacity; i++)
            {
                _frameSamplesMs[i] = 0f;
            }

            _sampleIndex = 0;
            _sampleCount = 0;
            _runningSumMs = 0f;
            AverageFrameTimeMs = 0f;
            CurrentFps = 0f;
            WorstFrameTimeMs = 0f;
        }
    }
}
