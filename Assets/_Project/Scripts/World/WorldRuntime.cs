using UnityEngine;
using VelocityX.AI;
using VelocityX.Core;
using VelocityX.Races;
using VelocityX.Save;
using VelocityX.Vehicle;

namespace VelocityX.World
{
    /// <summary>
    /// Scene-level world host placed on World_Core. Spawns the player car on the road
    /// network, binds the chase camera, configures URP ambient lighting and kicks off
    /// chunk streaming. Also provides a rotating garage preview for the Garage scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WorldRuntime : MonoBehaviour
    {
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private DayNightCycle _dayNightCycle;
        [SerializeField] private bool _isGaragePreview;

        private VehicleController _previewCar;
        private float _previewYaw;

        private void Start()
        {
            if (_cameraRig == null) _cameraRig = FindObjectOfType<CameraRig>();
            if (_dayNightCycle == null) _dayNightCycle = FindObjectOfType<DayNightCycle>();

            var graph = ServiceLocator.Get<RoadGraph>();
            var garage = ServiceLocator.Get<GarageManager>();
            var cfg = ConfigCatalog.GetCar(garage != null ? garage.SelectedCarId : 0);

            if (_isGaragePreview)
            {
                if (cfg != null) _previewCar = VehicleFactory.Create(cfg, transform.position, transform.rotation, false);
                if (_cameraRig != null)
                {
                    _cameraRig.SetMode(CameraMode.Orbit);
                    _cameraRig.SetTarget(transform, true);
                }
                return;
            }

            if (graph == null || garage == null || cfg == null)
            {
                Debug.LogError("[VelocityX] WorldRuntime missing core services.");
                return;
            }

            graph.GetStartGrid(1, out Vector3[] positions, out Quaternion[] rotations);
            Vector3 spawn = positions[0];
            spawn.y = graph.ElevationAt(spawn.x, spawn.z) + 0.25f;
            var player = garage.SpawnPlayer(cfg, spawn, rotations[0]);
            if (_cameraRig != null && player != null)
            {
                _cameraRig.SetMode(CameraMode.Chase);
                _cameraRig.SetTarget(player.transform, true);
            }
            ServiceLocator.Get<ChunkStreamer>()?.SetWorldActive(true);
            ServiceLocator.Get<TrafficManager>()?.SetWorldActive(true);
            ServiceLocator.Get<Races.ActivityManager>()?.SetWorldActive(true);
            ServiceLocator.Get<Races.RaceManager>()?.SetWorldActive(true);
            if (SceneFlow.Instance != null && !SceneFlow.Instance.IsTransitioning)
                SceneFlow.Instance.SetScreen(GameScreen.World);

            EventBus.Publish(new ToastEvent { Title = "VELOCITY X", Detail = "Free Roam — Drive anywhere", Duration = 2.6f });
        }

        private void Update()
        {
            if (!_isGaragePreview || _previewCar == null) return;
            _previewYaw += Time.deltaTime * 12f;
            var cfg = ConfigCatalog.GetCar(ServiceLocator.Get<GarageManager>()?.SelectedCarId ?? 0);
            if (cfg != null && _previewCar.Config.CarId != cfg.CarId)
            {
                Destroy(_previewCar.gameObject);
                _previewCar = VehicleFactory.Create(cfg, transform.position, transform.rotation, false);
            }
            var r = _previewCar.Rigidbody;
            if (r != null)
            {
                r.position = transform.position;
                r.rotation = Quaternion.Euler(0f, _previewYaw, 0f);
                r.linearVelocity = Vector3.zero;
                r.Sleep();
            }
        }
    }
}
