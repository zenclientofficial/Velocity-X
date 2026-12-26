using System;
using System.Collections.Generic;
using UnityEngine;

namespace VelocityX.Core
{
    /// <summary>
    /// Static typed publish/subscribe bus. Subscription is by delegate; publishing uses a
    /// cached per-type list so no per-frame collections are allocated on the hot path.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Subscribers = new Dictionary<Type, List<Delegate>>(64);
        private static readonly Dictionary<Type, Delegate> Cache = new Dictionary<Type, Delegate>(64);

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Type t = typeof(T);
            if (!Subscribers.TryGetValue(t, out var list))
            {
                list = new List<Delegate>(4);
                Subscribers[t] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
            Cache[t] = null;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Type t = typeof(T);
            if (!Subscribers.TryGetValue(t, out var list)) return;
            list.Remove(handler);
            Cache[t] = null;
        }

        public static void Publish<T>(T payload)
        {
            Type t = typeof(T);
            if (!Subscribers.TryGetValue(t, out var list) || list.Count == 0) return;
            if (!Cache.TryGetValue(t, out var cached) || cached == null)
            {
                Action<T> agg = null;
                for (int i = 0; i < list.Count; i++) agg += (Action<T>)list[i];
                cached = agg;
                Cache[t] = agg;
            }
            ((Action<T>)cached)?.Invoke(payload);
        }

        public static void Clear()
        {
            Subscribers.Clear();
            Cache.Clear();
        }

        public static int SubscriberCount<T>()
        {
            return Subscribers.TryGetValue(typeof(T), out var list) ? list.Count : 0;
        }
    }

    // -------------------------------------------------------------------------
    // Strongly typed game events (structs => zero allocation when published)
    // -------------------------------------------------------------------------

    public struct SpeedChangedEvent { public float SpeedKmh; public float Rpm; public int Gear; }
    public struct DamageChangedEvent { public float Integrity; public float EngineHealth; public bool LimpMode; }
    public struct TireStateChangedEvent { public int WheelIndex; public byte TireState; public bool Detached; }
    public struct ImpactEvent { public Vector3 Position; public float Impulse; public float Severity; }
    public struct SurfaceChangedEvent { public byte Surface; }
    public struct NitroEvent { public float Charge; public bool Active; }
    public struct DriftEvent { public float Angle; public float ScoreDelta; public bool IsDrifting; }
    public struct CheckpointPassedEvent { public int Index; public int Total; public float Elapsed; public bool WrongWay; }
    public struct RaceStateEvent { public byte State; public string EventName; public float TimeRemaining; public int Position; }
    public struct ActivityScoredEvent { public byte ActivityType; public float Score; public float Distance; public float Airtime; }
    public struct CurrencyChangedEvent { public int Currency; public int XP; public int Reputation; public int Level; }
    public struct ToastEvent { public string Title; public string Detail; public float Duration; }
    public struct WrongWayEvent { public bool WrongWay; }
    public struct RewindEvent { public bool Active; public float Remaining; }
    public struct WeatherChangedEvent { public byte Weather; public float Blend; }
    public struct QualityChangedEvent { public byte Tier; public float RenderScale; public int TargetFps; }
    public struct PhotoCapturedEvent { public string Path; }
    public struct GearShiftEvent { public int From; public int To; public float Duration; }
    public struct WheelBlowoutEvent { public int WheelIndex; public Vector3 Position; }
    public struct WheelDetachedEvent { public int WheelIndex; public Vector3 Position; }
    public struct OriginShiftedEvent { public Vector3 Delta; }
}
