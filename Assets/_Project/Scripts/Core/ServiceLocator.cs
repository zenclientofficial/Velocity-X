using System;
using System.Collections.Generic;

namespace VelocityX.Core
{
    public interface IService
    {
        int Priority { get; }
        void Initialize();
        void Shutdown();
    }

    /// <summary>
    /// Simple deterministic service registry and tick dispatcher. GameLoop is the only
    /// MonoBehaviour that walks services, keeping Update/FixedUpdate allocation-free.
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, IService> Services = new Dictionary<Type, IService>(64);
        private static readonly List<IService> Ordered = new List<IService>(64);
        private static readonly List<ITickable> Tickables = new List<ITickable>(64);
        private static readonly List<IFixedTickable> FixedTickables = new List<IFixedTickable>(32);
        private static readonly List<ILateTickable> LateTickables = new List<ILateTickable>(32);
        private static bool _initialized;

        public interface ITickable { void OnTick(float dt); }
        public interface IFixedTickable { void OnFixedTick(float dt); }
        public interface ILateTickable { void OnLateTick(float dt); }

        public static void Register(IService service)
        {
            if (service == null) return;
            Type t = service.GetType();
            // Register under the concrete type and every implemented interface that derives IService.
            Services[t] = service;
            Type[] interfaces = t.GetInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                if (interfaces[i] != typeof(IService) && typeof(IService).IsAssignableFrom(interfaces[i]))
                    Services[interfaces[i]] = service;
            }
            Ordered.Add(service);
            if (service is ITickable tick) Tickables.Add(tick);
            if (service is IFixedTickable fixedTick) FixedTickables.Add(fixedTick);
            if (service is ILateTickable lateTick) LateTickables.Add(lateTick);
        }

        public static void Unregister(IService service)
        {
            if (service == null) return;
            Ordered.Remove(service);
            if (service is ITickable tick) Tickables.Remove(tick);
            if (service is IFixedTickable fixedTick) FixedTickables.Remove(fixedTick);
            if (service is ILateTickable lateTick) LateTickables.Remove(lateTick);
            Type t = service.GetType();
            if (Services.TryGetValue(t, out var current) && ReferenceEquals(current, service)) Services.Remove(t);
            Type[] interfaces = t.GetInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                if (interfaces[i] != typeof(IService) && typeof(IService).IsAssignableFrom(interfaces[i]))
                {
                    if (Services.TryGetValue(interfaces[i], out var cur) && ReferenceEquals(cur, service))
                        Services.Remove(interfaces[i]);
                }
            }
        }

        public static T Get<T>() where T : class, IService
        {
            return Services.TryGetValue(typeof(T), out var s) ? s as T : null;
        }

        public static bool TryGet<T>(out T service) where T : class, IService
        {
            if (Services.TryGetValue(typeof(T), out var s) && s is T typed)
            {
                service = typed;
                return true;
            }
            service = null;
            return false;
        }

        public static void InitializeAll()
        {
            if (_initialized) return;
            _initialized = true;
            Ordered.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            Tickables.Sort((a, b) => ((IService)a).Priority.CompareTo(((IService)b).Priority));
            FixedTickables.Sort((a, b) => ((IService)a).Priority.CompareTo(((IService)b).Priority));
            LateTickables.Sort((a, b) => ((IService)a).Priority.CompareTo(((IService)b).Priority));
            for (int i = 0; i < Ordered.Count; i++) Ordered[i].Initialize();
        }

        public static void Tick(float dt)
        {
            for (int i = 0; i < Tickables.Count; i++) Tickables[i].OnTick(dt);
        }

        public static void FixedTick(float dt)
        {
            for (int i = 0; i < FixedTickables.Count; i++) FixedTickables[i].OnFixedTick(dt);
        }

        public static void LateTick(float dt)
        {
            for (int i = 0; i < LateTickables.Count; i++) LateTickables[i].OnLateTick(dt);
        }

        public static void ShutdownAll()
        {
            for (int i = Ordered.Count - 1; i >= 0; i--) Ordered[i].Shutdown();
            Services.Clear();
            Ordered.Clear();
            Tickables.Clear();
            FixedTickables.Clear();
            LateTickables.Clear();
            EventBus.Clear();
            _initialized = false;
        }

        public static int Count => Ordered.Count;
    }
}
