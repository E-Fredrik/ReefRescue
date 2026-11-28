using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Reef
{
    public class ReefProgressTracker : MonoBehaviour
    {
        [SerializeField] private Wallet wallet;
        [SerializeField] private int[] zoneHealBonuses = { 60, 90, 120 };

        readonly Dictionary<ZoneId, ZoneHealth> zones = new Dictionary<ZoneId, ZoneHealth>();
        readonly HashSet<ZoneId> rewardedZones = new HashSet<ZoneId>();
        bool allHealedRaised;

        public bool AreAllZonesHealed => CheckAllHealed();
        public int HealedZoneCount => CountHealed();
        public float AverageHealth => ComputeAverageHealth();

        void Start() => RefreshZoneCache();

        void OnEnable()
        {
            GameEvents.ZoneHealed += OnZoneHealed;
        }

        void OnDisable()
        {
            GameEvents.ZoneHealed -= OnZoneHealed;
        }

        public void RefreshZoneCache()
        {
            zones.Clear();
            foreach (var zh in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
                zones[zh.Zone] = zh;
        }

        public void RegisterZones(params ZoneHealth[] zoneList)
        {
            zones.Clear();
            if (zoneList == null) return;
            foreach (var z in zoneList)
                if (z) zones[z.Zone] = z;
        }

        public void RestoreRewardedZones(IEnumerable<ZoneId> rewarded)
        {
            rewardedZones.Clear();
            if (rewarded != null)
            {
                foreach (var id in rewarded)
                    rewardedZones.Add(id);
            }
            allHealedRaised = CheckAllHealed();
        }

        public void RestoreRewardedZones(bool lagoonHealed, bool gardenHealed, bool dropOffHealed)
        {
            rewardedZones.Clear();
            if (lagoonHealed) rewardedZones.Add(ZoneId.Lagoon);
            if (gardenHealed) rewardedZones.Add(ZoneId.CoralGarden);
            if (dropOffHealed) rewardedZones.Add(ZoneId.DropOff);
            allHealedRaised = CheckAllHealed();
        }

        public ZoneHealth GetZone(ZoneId id)
        {
            if (zones.Count == 0) RefreshZoneCache();
            return zones.TryGetValue(id, out var zh) ? zh : null;
        }

        void OnZoneHealed(ZoneId id)
        {
            if (rewardedZones.Add(id) && wallet)
            {
                var idx = (int)id;
                var bonus = zoneHealBonuses != null && idx >= 0 && idx < zoneHealBonuses.Length ? zoneHealBonuses[idx] : 75;
                wallet.Add(bonus);
            }

            if (!allHealedRaised && CheckAllHealed())
            {
                allHealedRaised = true;
                GameEvents.RaiseAllZonesHealed();
            }
        }

        bool CheckAllHealed()
        {
            if (zones.Count == 0) RefreshZoneCache();
            var z1 = GetZone(ZoneId.Lagoon);
            var z2 = GetZone(ZoneId.CoralGarden);
            var z3 = GetZone(ZoneId.DropOff);
            if (!z1 || !z2 || !z3) return false;
            return z1.Value >= 0.999f && z2.Value >= 0.999f && z3.Value >= 0.999f;
        }

        int CountHealed()
        {
            if (zones.Count == 0) RefreshZoneCache();
            var c = 0;
            foreach (var z in zones.Values)
                if (z && z.Value >= 0.999f) c++;
            return c;
        }

        float ComputeAverageHealth()
        {
            if (zones.Count == 0) RefreshZoneCache();
            if (zones.Count == 0) return 0f;
            var sum = 0f;
            foreach (var z in zones.Values)
                if (z) sum += z.Value;
            return sum / zones.Count;
        }
    }
}
