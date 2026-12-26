using System;
using System.Collections.Generic;
using UnityEngine;

namespace VelocityX.Core
{
    public interface IPoolable
    {
        void OnAcquired();
        void OnReleased();
    }

    /// <summary>
    /// Fixed-capacity object pool backed by a stack; avoids runtime Instantiate/Destroy GC spikes.
    /// All hot-path FX, traffic and detached wheels are acquired through this type.
    /// </summary>
    public sealed class ObjectPool<T> where T : MonoBehaviour, IPoolable
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Stack<T> _free = new Stack<T>(64);
        private readonly List<T> _all = new List<T>(64);
        private readonly int _capacity;
        private int _activeCount;

        public int ActiveCount => _activeCount;
        public int FreeCount => _free.Count;
        public int TotalCount => _all.Count;
        public int Capacity => _capacity;

        public ObjectPool(T prefab, Transform root, int prewarm, int capacity)
        {
            _prefab = prefab;
            _root = root;
            _capacity = capacity;
            Prewarm(prewarm);
        }

        public void Prewarm(int count)
        {
            int target = Mathf.Min(count, _capacity);
            for (int i = _all.Count; i < target; i++) CreateInstance();
        }

        private T CreateInstance()
        {
            T instance = UnityEngine.Object.Instantiate(_prefab, _root);
            instance.gameObject.SetActive(false);
            instance.OnReleased();
            _all.Add(instance);
            _free.Push(instance);
            return instance;
        }

        public T Acquire(Vector3 position, Quaternion rotation)
        {
            if (_activeCount >= _capacity) return null;
            T item = _free.Count > 0 ? _free.Pop() : CreateInstance();
            if (item == null) return null;
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            item.OnAcquired();
            _activeCount++;
            return item;
        }

        public void Release(T item)
        {
            if (item == null || !_all.Contains(item)) return;
            if (item.gameObject.activeSelf) _activeCount--;
            item.gameObject.SetActive(false);
            item.OnReleased();
            _free.Push(item);
        }

        public void ReleaseAll()
        {
            while (_free.Count < _all.Count)
            {
                T item = _free.Peek();
                Release(item);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i] != null) UnityEngine.Object.Destroy(_all[i].gameObject);
            }
            _all.Clear();
            _free.Clear();
            _activeCount = 0;
        }
    }
}
