using UnityEngine;
using VelocityX.Core;
using VelocityX.Vehicle;

namespace VelocityX.Save
{
    /// <summary>
    /// Currency / XP / reputation economy, level curve and purchase transaction validation.
    /// All awards publish CurrencyChangedEvent so HUD & UI stay in sync.
    /// </summary>
    public sealed class EconomySystem : IService
    {
        private readonly SaveManager _save;
        public int Priority => -90;

        public int Currency => _save.Profile.Currency;
        public int XP => _save.Profile.XP;
        public int Reputation => _save.Profile.Reputation;
        public int Level => LevelFromXP(XP);

        public EconomySystem(SaveManager save) => _save = save;
        public void Initialize() => Publish();
        public void Shutdown() { }

        public static int LevelFromXP(int xp)
        {
            int level = 1;
            long threshold = 1000;
            while (xp >= threshold && level < 50)
            {
                level++;
                threshold = (long)(threshold * 1.32f + 250);
            }
            return level;
        }

        public static float LevelProgress(int xp)
        {
            int level = LevelFromXP(xp);
            long prev = 0, next = 1000;
            for (int i = 1; i < level; i++)
            {
                prev = next;
                next = (long)(next * 1.32f + 250);
            }
            return Mathf.Clamp01((xp - prev) / Mathf.Max(1f, next - prev));
        }

        public void Award(int currency, int xp, int reputation = 0, string reason = "")
        {
            var p = _save.Profile;
            p.Currency = Mathf.Max(0, p.Currency + currency);
            p.XP = Mathf.Max(0, p.XP + xp);
            p.Reputation = Mathf.Max(0, p.Reputation + reputation);
            _save.MarkDirty();
            Publish();
            if (!string.IsNullOrEmpty(reason))
                EventBus.Publish(new ToastEvent
                {
                    Title = reason,
                    Detail = $"+{currency} CR  +{xp} XP" + (reputation > 0 ? $"  +{reputation} REP" : ""),
                    Duration = 2.4f
                });
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || _save.Profile.Currency < amount) return false;
            _save.Profile.Currency -= amount;
            _save.MarkDirty();
            Publish();
            return true;
        }

        public bool CanAfford(int amount) => _save.Profile.Currency >= amount;

        public static int UpgradeCost(UpgradeConfig cfg, int currentLevel)
        {
            if (cfg == null || currentLevel < 0 || currentLevel >= cfg.MaxLevel) return int.MaxValue;
            return currentLevel < cfg.Costs.Length ? cfg.Costs[currentLevel] : int.MaxValue;
        }

        public void RecordEventResult(string eventId, float time, float score, bool completed)
        {
            var events = _save.Profile.Events;
            EventRecord rec = null;
            for (int i = 0; i < events.Count; i++)
                if (events[i].EventId == eventId) { rec = events[i]; break; }
            if (rec == null)
            {
                rec = new EventRecord { EventId = eventId };
                events.Add(rec);
            }
            if (completed)
            {
                rec.Completions++;
                if (time > 0f && (rec.BestTime <= 0f || time < rec.BestTime)) rec.BestTime = time;
                if (score > rec.BestScore) rec.BestScore = score;
            }
            _save.MarkDirty();
        }

        public EventRecord GetEventRecord(string eventId)
        {
            var events = _save.Profile.Events;
            for (int i = 0; i < events.Count; i++)
                if (events[i].EventId == eventId) return events[i];
            return null;
        }

        private void Publish()
        {
            EventBus.Publish(new CurrencyChangedEvent
            {
                Currency = _save.Profile.Currency,
                XP = _save.Profile.XP,
                Reputation = _save.Profile.Reputation,
                Level = Level
            });
        }
    }
}
