using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class ZoneHealth : MonoBehaviour
    {
        [SerializeField] private ZoneId zone;
        [SerializeField] private ZoneSettings settings;

        ZoneHealthMeter meter;
        CoralHealth[] corals;
        PlantingSpot[] spots;
        bool healedOnce;
        int trashRemovedCount;

        public ZoneId Zone => zone;
        public bool HealedOnce => healedOnce;
        public float Value => meter != null ? meter.Value : 0f;
        public ZoneSettings Settings => settings;
        public IReadOnlyList<PlantingSpot> Spots => spots;
        public int TotalPlantSpots => spots != null ? spots.Length : 0;

        public int PlantedCount
        {
            get
            {
                if (spots == null) return 0;
                var c = 0;
                for (var i = 0; i < spots.Length; i++)
                    if (spots[i] && spots[i].IsPlanted) c++;
                return c;
            }
        }

        public int TrashRequiredToHeal => settings == null
            ? 1
            : Mathf.Max(1, Mathf.CeilToInt(Mathf.Clamp01(1f - TotalPlantSpots * settings.PlantGain) / Mathf.Max(0.001f, settings.TrashGain) - 0.001f));

        public int TrashCollectedCount => Value >= 0.999f
            ? TrashRequiredToHeal
            : Mathf.Clamp(trashRemovedCount, 0, TrashRequiredToHeal);

        void Awake() => Init(settings);

        public void Init(ZoneSettings zoneSettings)
        {
            settings = zoneSettings;
            corals = GetComponentsInChildren<CoralHealth>();
            spots = GetComponentsInChildren<PlantingSpot>();
            meter = new ZoneHealthMeter(settings.TrashGain, settings.PlantGain, spots.Length);
            trashRemovedCount = 0;
            ShowOnCorals();
        }

        void OnEnable() => GameEvents.TrashRemoved += OnTrashRemoved;

        void OnDisable() => GameEvents.TrashRemoved -= OnTrashRemoved;

        void Start() => GameEvents.RaiseZoneHealthChanged(zone, Value);

        public void OnTrashRemoved(ZoneId trashZone)
        {
            if (trashZone != zone) return;
            trashRemovedCount++;
            var before = Value;
            meter.RemoveTrash();
            Announce(before);
        }

        public void Add(float amount)
        {
            var before = Value;
            meter.Add(amount);
            SyncTrashCountToValue();
            Announce(before);
        }

        void SyncTrashCountToValue()
        {
            if (settings == null) return;
            var plantHealth = PlantedCount * settings.PlantGain;
            trashRemovedCount = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Max(0f, Value - plantHealth) / Mathf.Max(0.001f, settings.TrashGain)),
                0, TrashRequiredToHeal);
        }

        public void ShowEndingHealth(float targetHealth)
        {
            if (meter == null) return;
            var before = Value;
            meter.Add(targetHealth - Value);
            SyncTrashCountToValue();
            if (before == Value) return;
            ShowOnCorals();
            GameEvents.RaiseZoneHealthChanged(zone, Value);
        }

        public void Plant(PlantingSpot spot, Vector3? from = null)
        {
            if (spot.IsPlanted) return;
            var before = Value;
            spot.Plant(settings.GrowSeconds, from);
            meter.PlantCoral();
            Announce(before);
        }

        public void RestoreState(float targetHealth, IEnumerable<int> plantedIndices, bool wasHealedOnce = false)
        {
            if (meter == null) Init(settings);
            if (plantedIndices != null && spots != null)
            {
                foreach (var idx in plantedIndices)
                {
                    if (idx >= 0 && idx < spots.Length && !spots[idx].IsPlanted)
                    {
                        spots[idx].Plant(0f);
                        meter.PlantCoral();
                    }
                }
            }
            meter.Restore(targetHealth);
            SyncTrashCountToValue();
            healedOnce = wasHealedOnce || Value >= 0.999f;
            ShowOnCorals();
            GameEvents.RaiseZoneHealthChanged(zone, Value);
        }

        void Announce(float before)
        {
            if (before == Value) return;
            ShowOnCorals();
            GameEvents.RaiseZoneHealthChanged(zone, Value);
            if (!meter.IsHealed) return;
            healedOnce = true;
            GameEvents.RaiseZoneHealed(zone);
        }

        void ShowOnCorals()
        {
            foreach (var coral in corals)
            {
                if (!healedOnce)
                {
                    coral.SetHealth(Value * settings.ColourBeforeHealed);
                    continue;
                }
                coral.SetWave(coral.transform.position, 0f);
                coral.SetHealth(Value);
            }
        }
    }
}
