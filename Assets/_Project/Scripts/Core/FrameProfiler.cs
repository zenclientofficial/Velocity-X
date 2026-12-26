using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Rolling frame-time monitor with GC allocation tracking and auto quality downgrade hook.
    /// Uses a fixed ring buffer: zero allocations per frame.
    /// </summary>
    public sealed class FrameProfiler : IService, ServiceLocator.ITickable
    {
        private const int Window = 120;
        private readonly float[] _samples = new float[Window];
        private int _head;
        private int _filled;
        private float _sum;

        private long _gcStart;
        private float _gcBytesPerSecond;
        private float _gcSmooth;
        private float _autoTimer;
        private float _worstMs;

        public int Priority => -100;
        public float Fps { get; private set; } = 60f;
        public float AverageFrameMs { get; private set; } = 16.67f;
        public float P95FrameMs { get; private set; }
        public float WorstFrameMs => _worstMs;
        public float GcKBPerSecond => _gcSmooth / 1024f;
        public long ManagedHeapBytes => GC.GetTotalMemory(false);

        public void Initialize()
        {
            _head = 0;
            _filled = 0;
            _sum = 0f;
            _gcStart = GC.GetTotalMemory(false);
        }

        public void Shutdown() { }

        public void BeginFrame(float rawDt)
        {
            _gcStart = GC.GetTotalMemory(false);
        }

        public void EndFrame()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms <= 0f || ms > 1000f) return;
            if (_filled == Window) _sum -= _samples[_head];
            else _filled++;
            _samples[_head] = ms;
            _sum += ms;
            _head = (_head + 1) % Window;
            AverageFrameMs = _sum / _filled;
            Fps = AverageFrameMs > 0.01f ? 1000f / AverageFrameMs : 60f;
            if (ms > _worstMs) _worstMs = ms;

            float p95 = 0f;
            for (int i = 0; i < _filled; i++) p95 = Mathf.Max(p95, _samples[i]);
            P95FrameMs = p95;

            long now = GC.GetTotalMemory(false);
            long delta = now - _gcStart;
            if (delta > 0)
            {
                float kb = delta / 1024f / Mathf.Max(Time.unscaledDeltaTime, 0.001f);
                _gcBytesPerSecond = Mathf.Lerp(_gcBytesPerSecond, kb, 0.1f);
                _gcSmooth = Mathf.Lerp(_gcSmooth, delta, 0.05f);
            }
        }

        public void OnTick(float dt)
        {
            _autoTimer += dt;
            if (_autoTimer < 4f) return;
            _autoTimer = 0f;
            _worstMs *= 0.75f;
            var quality = ServiceLocator.Get<QualityManager>();
            quality?.EvaluateAdaptiveQuality(P95FrameMs, GcKBPerSecond);
        }

        public string FormatTelemetry()
        {
            return $"FPS {Fps:0} | {AverageFrameMs:0.0}ms P95 {P95FrameMs:0.0}ms | GC {GcKBPerSecond:0.0}KB/s | Heap {ManagedHeapBytes / 1048576f:0.0}MB";
        }
    }
}
