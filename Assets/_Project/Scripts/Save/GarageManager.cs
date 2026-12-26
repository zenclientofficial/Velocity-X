using UnityEngine;
using VelocityX.Vehicle;
using VelocityX.Core;

namespace VelocityX.Save
{
    /// <summary>
    /// Ownership, upgrades, paint/livery customization and player vehicle lifecycle.
    /// Effective stats are computed from base VehicleConfig plus installed upgrade levels.
    /// </summary>
    public sealed class GarageManager : IService
    {
        private readonly SaveManager _save;
        private readonly EconomySystem _economy;
        private VehicleController _playerVehicle;
        private Vector3 _lastSafePosition = new Vector3(0f, 1.5f, -20f);
        private Quaternion _lastSafeRotation = Quaternion.identity;
        private bool _worldActive;

        public int Priority => -20;
        public VehicleController PlayerVehicle => _playerVehicle;
        public int SelectedCarId => _save.Profile.SelectedCar;

        public GarageManager(SaveManager save, EconomySystem economy)
        {
            _save = save;
            _economy = economy;
        }

        public void Initialize() { }
        public void Shutdown() { }
        public void SetWorldActive(bool active) => _worldActive = active;

        public CarOwnedState GetState(int carId)
        {
            var cars = _save.Profile.Cars;
            for (int i = 0; i < cars.Count; i++)
                if (cars[i].CarId == carId) return cars[i];
            var newState = new CarOwnedState { CarId = carId, Owned = carId == 0, Upgrades = new int[4] };
            cars.Add(newState);
            return newState;
        }

        public bool IsOwned(int carId) => GetState(carId).Owned;
        public int UpgradeLevel(int carId, UpgradeType type) => GetState(carId).Upgrades[(int)type];

        public bool PurchaseCar(VehicleConfig config)
        {
            if (config == null || IsOwned(config.CarId)) return false;
            if (_save.Profile.Reputation < config.UnlockReputation)
            {
                EventBus.Publish(new ToastEvent { Title = "LOCKED", Detail = $"Requires {config.UnlockReputation} REP", Duration = 2f });
                return false;
            }
            if (!_economy.TrySpend(config.Price)) return false;
            GetState(config.CarId).Owned = true;
            _save.MarkDirty();
            SelectCar(config.CarId);
            EventBus.Publish(new ToastEvent { Title = "CAR UNLOCKED", Detail = config.DisplayName, Duration = 2.5f });
            return true;
        }

        public bool InstallUpgrade(int carId, UpgradeType type, UpgradeConfig cfg)
        {
            var state = GetState(carId);
            int level = state.Upgrades[(int)type];
            if (cfg == null || level >= cfg.MaxLevel) return false;
            int cost = EconomySystem.UpgradeCost(cfg, level);
            if (!_economy.TrySpend(cost)) return false;
            state.Upgrades[(int)type] = level + 1;
            _save.MarkDirty();
            if (_playerVehicle != null && _playerVehicle.Config.CarId == carId)
                _playerVehicle.ApplyUpgrades(state.Upgrades);
            EventBus.Publish(new ToastEvent { Title = cfg.DisplayName.ToUpperInvariant(), Detail = $"LEVEL {level + 1}", Duration = 1.8f });
            return true;
        }

        public void SetPaint(int carId, int swatchIndex)
        {
            var state = GetState(carId);
            state.PaintIndex = swatchIndex;
            _save.MarkDirty();
            if (_playerVehicle != null && _playerVehicle.Config.CarId == carId)
                _playerVehicle.ApplyPaint(state.PaintIndex, state.LiveryIndex);
        }

        public void SetLivery(int carId, int liveryIndex)
        {
            var state = GetState(carId);
            state.LiveryIndex = liveryIndex % 4;
            _save.MarkDirty();
            if (_playerVehicle != null && _playerVehicle.Config.CarId == carId)
                _playerVehicle.ApplyPaint(state.PaintIndex, state.LiveryIndex);
        }

        public VehicleStats ComputeStats(VehicleConfig cfg, CarOwnedState state)
        {
            float eng = 1f + state.Upgrades[(int)UpgradeType.Engine] * 0.09f;
            float tire = 1f + state.Upgrades[(int)UpgradeType.Tires] * 0.07f;
            float nitro = 1f + state.Upgrades[(int)UpgradeType.Nitro] * 0.16f;
            float susp = 1f + state.Upgrades[(int)UpgradeType.Suspension] * 0.08f;
            return new VehicleStats
            {
                TopSpeed = cfg.EstimatedTopSpeedKmh * Mathf.Sqrt(eng),
                Acceleration = cfg.EstimatedAccelIndex * eng,
                Handling = (cfg.FrontGrip + cfg.RearGrip) * 50f * tire * susp,
                Braking = cfg.BrakeTorque / cfg.Mass * 100f * tire,
                Nitro = cfg.NitroForce / cfg.Mass * 10f * nitro,
                Durability = cfg.StructuralIntegrity * cfg.DamageResistance
            };
        }

        /// <summary>Spawns or replaces the player car in the world.</summary>
        public VehicleController SpawnPlayer(VehicleConfig config, Vector3 position, Quaternion rotation)
        {
            if (config == null) return null;
            if (_playerVehicle != null)
            {
                Object.Destroy(_playerVehicle.gameObject);
                _playerVehicle = null;
            }
            var state = GetState(config.CarId);
            _save.Profile.SelectedCar = config.CarId;
            _lastSafePosition = position;
            _lastSafeRotation = rotation;
            _playerVehicle = VehicleFactory.Create(config, position, rotation, true);
            _playerVehicle.ApplyUpgrades(state.Upgrades);
            _playerVehicle.ApplyPaint(state.PaintIndex, state.LiveryIndex);
            _save.MarkDirty();
            return _playerVehicle;
        }

        public void RespawnPlayer()
        {
            if (_playerVehicle == null) return;
            _playerVehicle.Teleport(_lastSafePosition, _lastSafeRotation);
            _playerVehicle.Repair();
            EventBus.Publish(new ToastEvent { Title = "RESET", Detail = "Vehicle repaired & placed on road", Duration = 1.4f });
        }

        public void RememberSafePosition(Vector3 pos, Quaternion rot)
        {
            _lastSafePosition = pos;
            _lastSafeRotation = rot;
        }

        public void SelectCar(int carId)
        {
            _save.Profile.SelectedCar = carId;
            _save.MarkDirty();
            if (_worldActive && _playerVehicle != null && _playerVehicle.Config.CarId != carId)
            {
                var cfg = ConfigCatalog.GetCar(carId);
                if (cfg != null && IsOwned(carId))
                {
                    Vector3 pos = _playerVehicle.transform.position;
                    Quaternion rot = _playerVehicle.transform.rotation;
                    SpawnPlayer(cfg, pos, rot);
                }
            }
        }

        public void QuickSwitchCar()
        {
            var cars = ConfigCatalog.Cars;
            if (cars == null || cars.Length == 0) return;
            int start = SelectedCarId;
            for (int step = 1; step <= cars.Length; step++)
            {
                int id = (start + step) % cars.Length;
                if (IsOwned(id) && cars[id] != null)
                {
                    SelectCar(id);
                    EventBus.Publish(new ToastEvent { Title = "CAR SWITCH", Detail = cars[id].DisplayName, Duration = 1.4f });
                    return;
                }
            }
        }
    }
}
