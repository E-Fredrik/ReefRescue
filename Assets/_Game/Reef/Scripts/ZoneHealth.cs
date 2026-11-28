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

        public ZoneId Zone => zone;
        public float Value => meter.Value;
        public ZoneSettings Settings => settings;
        public IReadOnlyList<PlantingSpot> Spots => spots;

        void Awake() => Init(settings);

        public void Init(ZoneSettings zoneSettings)
        {
            settings = zoneSettings;
            corals = GetComponentsInChildren<CoralHealth>();
            spots = GetComponentsInChildren<PlantingSpot>();
            meter = new ZoneHealthMeter(settings.TrashGain, settings.PlantGain, spots.Length);
            ShowOnCorals();
        }

        void OnEnable() => GameEvents.TrashRemoved += OnTrashRemoved;

        void OnDisable() => GameEvents.TrashRemoved -= OnTrashRemoved;

        void Start() => GameEvents.RaiseZoneHealthChanged(zone, Value);

        public void OnTrashRemoved(ZoneId trashZone)
        {
            if (trashZone != zone) return;
            var before = Value;
            meter.RemoveTrash();
            Announce(before);
        }

        public void Add(float amount)
        {
            var before = Value;
            meter.Add(amount);
            Announce(before);
        }

        public void Plant(PlantingSpot spot)
        {
            if (spot.IsPlanted) return;
            var before = Value;
            spot.Plant(settings.GrowSeconds);
            meter.PlantCoral();
            Announce(before);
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
