using UnityEngine;
using VelocityX.Core;
using VelocityX.Save;
using VelocityX.Vehicle;

namespace VelocityX.UI
{
    /// <summary>
    /// Garage UI: car selection/purchase, four upgrade categories with live costs,
    /// paint swatches, livery selection and live performance stat bars.
    /// </summary>
    public sealed class GarageUI
    {
        private readonly GameObject _root;
        private readonly Text _carName, _carClass, _statsText, _economyText;
        private readonly Text[] _upgradeLabels = new Text[4];
        private readonly UnityEngine.UI.Button[] _carButtons = new UnityEngine.UI.Button[8];
        private int _selectedCar = -1;

        public GameObject Root => _root;

        public GarageUI(Transform parent, SaveManager save, EconomySystem economy, GarageManager garage)
        {
            _root = UIFactory.Panel(parent, "GarageUI", UIColors.PanelSolid,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform p = _root.transform;
            UIFactory.Label(p, "Title", "GARAGE", 64, UIColors.Accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-400, 420), new Vector2(400, 490), true);
            _economyText = UIFactory.Label(p, "Economy", "", 26, UIColors.Gold, TextAnchor.MiddleRight,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-600, -90), new Vector2(-40, -40), true);
            _carName = UIFactory.Label(p, "CarName", "", 48, UIColors.Text, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -150), new Vector2(760, -80), true);
            _carClass = UIFactory.Label(p, "CarClass", "", 26, UIColors.Muted, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -200), new Vector2(760, -155));
            _statsText = UIFactory.Label(p, "Stats", "", 28, UIColors.Text, TextAnchor.UpperLeft,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(70, -130), new Vector2(760, 180));

            BuildCarButtons(p, garage);
            BuildUpgradeButtons(p, garage);
            BuildPaintButtons(p, garage);

            UIFactory.MakeButton(p, "Drive", "DRIVE", new Vector2(-640, -430), new Vector2(300, 80),
                () => SceneFlow.Instance?.StartFreeRoam(), UIColors.Accent, 32);
            UIFactory.MakeButton(p, "Back", "MAIN MENU", new Vector2(-310, -430), new Vector2(300, 80),
                () => SceneFlow.Instance?.GoToMainMenu(), UIColors.Button, 28);

            EventBus.Subscribe<CurrencyChangedEvent>(e =>
                _economyText.text = $"{e.Currency:N0} CR   •   {e.XP:N0} XP   •   REP {e.Reputation}");
            _economyText.text = $"{economy.Currency:N0} CR   •   {economy.XP:N0} XP   •   REP {economy.Reputation}";
            SelectCar(garage.SelectedCarId, save, garage);
            SetVisible(false);
        }

        private void BuildCarButtons(Transform parent, GarageManager garage)
        {
            var cars = ConfigCatalog.Cars;
            if (cars == null) return;
            for (int i = 0; i < cars.Length; i++)
            {
                var c = cars[i];
                int id = c.CarId;
                _carButtons[id] = UIFactory.MakeButton(parent, "Car_" + id, c.DisplayName.ToUpperInvariant(),
                    new Vector2(-740 + id * 205, 330), new Vector2(190, 110),
                    () => SelectCar(id, ServiceLocator.Get<SaveManager>(), garage), UIColors.Button, 24);
            }
        }

        private void BuildUpgradeButtons(Transform parent, GarageManager garage)
        {
            UpgradeType[] types = { UpgradeType.Engine, UpgradeType.Tires, UpgradeType.Nitro, UpgradeType.Suspension };
            for (int i = 0; i < types.Length; i++)
            {
                int idx = i;
                UIFactory.MakeButton(parent, "Upgrade_" + i, "INSTALL",
                    new Vector2(620, 320 - i * 155), new Vector2(250, 62),
                    () =>
                    {
                        int car = garage.SelectedCarId;
                        garage.InstallUpgrade(car, types[idx], ConfigCatalog.GetUpgrade(types[idx]));
                        SelectCar(car, ServiceLocator.Get<SaveManager>(), garage);
                    }, UIColors.Button, 26);
                _upgradeLabels[i] = UIFactory.Label(parent, "UpgLbl_" + i, types[i].ToString().ToUpperInvariant(),
                    24, UIColors.Text, TextAnchor.MiddleRight,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(270, 320 - i * 155), new Vector2(760, 380 - i * 155), true);
            }
        }

        private void BuildPaintButtons(Transform parent, GarageManager garage)
        {
            for (int i = 0; i < 8; i++)
            {
                int sw = i;
                var colors = ConfigCatalog.GetCar(0)?.PaintSwatches;
                Color c = colors != null && sw < colors.Length ? colors[sw] : Color.white;
                UIFactory.MakeButton(parent, "Paint_" + i, string.Empty,
                    new Vector2(70 + i * 95, -330), new Vector2(78, 78),
                    () => garage.SetPaint(garage.SelectedCarId, sw), c, 18);
            }
            for (int l = 0; l < 4; l++)
            {
                int liv = l;
                UIFactory.MakeButton(parent, "Livery_" + l, "L" + (l + 1),
                    new Vector2(100 + l * 165, -440), new Vector2(140, 68),
                    () => garage.SetLivery(garage.SelectedCarId, liv), UIColors.Button, 26);
            }
        }

        private void SelectCar(int carId, SaveManager save, GarageManager garage)
        {
            if (save == null) return;
            var cfg = ConfigCatalog.GetCar(carId);
            if (cfg == null) return;
            _selectedCar = carId;
            var state = garage.GetState(carId);
            var stats = garage.ComputeStats(cfg, state);
            _carName.text = cfg.DisplayName.ToUpperInvariant();
            _carClass.text = $"{cfg.CarClass}  •  {cfg.Drivetrain}  •  {cfg.Subtitle}";
            _statsText.text =
                $"TOP SPEED     {stats.TopSpeed:0} KM/H\n\n" +
                $"ACCELERATION  {stats.Acceleration:0}\n\n" +
                $"HANDLING      {stats.Handling:0}\n\n" +
                $"BRAKING       {stats.Braking:0}\n\n" +
                $"NITRO         {stats.Nitro:0}\n\n" +
                $"DURABILITY    {stats.Durability:0}";

            UpgradeType[] types = { UpgradeType.Engine, UpgradeType.Tires, UpgradeType.Nitro, UpgradeType.Suspension };
            for (int i = 0; i < 4; i++)
            {
                var upCfg = ConfigCatalog.GetUpgrade(types[i]);
                int lvl = state.Upgrades[(int)types[i]];
                int cost = EconomySystem.UpgradeCost(upCfg, lvl);
                _upgradeLabels[i].text = cost == int.MaxValue
                    ? $"{types[i].ToString().ToUpperInvariant()}  MAX"
                    : $"{types[i].ToString().ToUpperInvariant()}  LV {lvl}/{upCfg.MaxLevel}  •  {cost:N0} CR";
            }

            // Purchase/select button overlay for this car.
            var buyBtn = carId < _carButtons.Length ? _carButtons[carId] : null;
            if (buyBtn != null)
            {
                var cap = buyBtn.GetComponentInChildren<Text>();
                if (cap != null)
                {
                    if (garage.IsOwned(carId)) cap.text = cfg.DisplayName.ToUpperInvariant();
                    else cap.text = cfg.DisplayName.ToUpperInvariant() + "\n" + cfg.Price.ToString("N0") + " CR";
                }
                buyBtn.onClick.RemoveAllListeners();
                buyBtn.onClick.AddListener(() =>
                {
                    ServiceLocator.Get<Audio.AudioManager>()?.PlayUiClick();
                    if (!garage.IsOwned(carId)) garage.PurchaseCar(cfg);
                    else garage.SelectCar(carId);
                    SelectCar(carId, save, garage);
                });
            }
        }

        public void SetVisible(bool v) => _root.SetActive(v);
        public void Refresh()
        {
            if (_selectedCar >= 0) SelectCar(_selectedCar, ServiceLocator.Get<SaveManager>(), ServiceLocator.Get<GarageManager>());
        }
    }
}
