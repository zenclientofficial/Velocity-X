using System;
using System.Collections.Generic;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Streaming
{
    /// <summary>
    /// Serialized additive scene load queue with priority by distance and cancellation.
    /// Prevents simultaneous async scene loads from saturating mobile IO/CPU.
    /// </summary>
    public sealed class ChunkLoader
    {
        private struct Request
        {
            public string SceneName;
            public int CellX, CellZ;
            public int Priority;
        }

        private readonly List<Request> _queue = new List<Request>(8);
        private readonly HashSet<string> _loading = new HashSet<string>();
        private bool _busy;

        public int PendingCount => _queue.Count;

        public void Enqueue(string sceneName, int cellX, int cellZ, int priority)
        {
            if (string.IsNullOrEmpty(sceneName) || _loading.Contains(sceneName)) return;
            for (int i = 0; i < _queue.Count; i++)
                if (_queue[i].SceneName == sceneName) return;
            _queue.Add(new Request { SceneName = sceneName, CellX = cellX, CellZ = cellZ, Priority = priority });
            _queue.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            if (!_busy) CoroutineRunner.Run(ProcessQueue());
        }

        public void Cancel(string sceneName)
        {
            for (int i = _queue.Count - 1; i >= 0; i--)
                if (_queue[i].SceneName == sceneName) _queue.RemoveAt(i);
        }

        private System.Collections.IEnumerator ProcessQueue()
        {
            _busy = true;
            while (_queue.Count > 0)
            {
                Request req = _queue[0];
                _queue.RemoveAt(0);
                if (UnityEngine.SceneManagement.SceneManager.GetSceneByName(req.SceneName).isLoaded) continue;
                _loading.Add(req.SceneName);
                var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(req.SceneName,
                    UnityEngine.SceneManagement.LoadSceneMode.Additive);
                while (!op.isDone) yield return null;
                _loading.Remove(req.SceneName);
            }
            _busy = false;
        }
    }
}
