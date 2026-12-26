using UnityEngine;
using VelocityX.AI;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.Vehicle;

namespace VelocityX.World
{
    /// <summary>
    /// Rebases world + dynamic entities around the player to keep float precision high
    /// during long open-world sessions. RoadGraph is analytic (world-space), so shifting
    /// only render/physics transforms preserves determinism.
    /// </summary>
    public sealed class FloatingOrigin
    {
        private Vector3 _offset;
        public Vector3 Offset => _offset;

        public void CheckAndRebase(Vector3 playerPosition, Transform worldRoot)
        {
            if (MathUtil.SqrMagnitudeXZ(playerPosition) < GameConstants.FloatingOriginThreshold * GameConstants.FloatingOriginThreshold)
                return;

            Vector3 delta = new Vector3(-playerPosition.x, 0f, -playerPosition.z);
            _offset += delta;
            if (worldRoot != null) worldRoot.position += delta;

            var player = ServiceLocator.Get<Save.GarageManager>()?.PlayerVehicle;
            if (player != null) player.Teleport(player.transform.position + delta, player.transform.rotation);

            var traffic = ServiceLocator.Get<AI.TrafficManager>();
            traffic?.ApplyOriginShift(delta);

            var detached = GameObject.FindObjectsOfType<Vehicle.DetachedWheel>();
            for (int i = 0; i < detached.Length; i++)
                detached[i].transform.position += delta;

            EventBus.Publish(new OriginShiftedEvent { Delta = delta });
        }

        public Vector3 ToRenderSpace(Vector3 worldPos) => worldPos + _offset;
    }
}
