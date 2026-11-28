using System;
using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.Player;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [RequireComponent(typeof(TrashCollector))]
    public class TrashSpill : MonoBehaviour
    {
        [SerializeField] private SpillSettings settings;
        [SerializeField] private SpillToast toast;

        readonly List<TrashItem> spilled = new List<TrashItem>();
        readonly Dictionary<TrashItem, float> zoneHealthTaken = new Dictionary<TrashItem, float>();
        readonly Dictionary<ZoneId, ZoneHealth> zones = new Dictionary<ZoneId, ZoneHealth>();
        readonly RaycastHit[] hits = new RaycastHit[16];
        TrashCollector collector;

        public bool HasSpill => spilled.Count > 0;
        public int SpilledCount => spilled.Count;
        public int LastSpillCount { get; private set; }
        public Vector3 SpillPosition { get; private set; }

        public event Action SpillChanged;
        public event Action<TrashType> Recovered;

        void Awake()
        {
            collector = GetComponent<TrashCollector>();
            foreach (var zone in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
                RegisterZone(zone);
        }

        public void RegisterZone(ZoneHealth zone)
        {
            if (zone) zones[zone.Zone] = zone;
        }

        public float ZoneHealthHeldBack(ZoneId zone)
        {
            var total = 0f;
            foreach (var pair in zoneHealthTaken)
                if (pair.Key && pair.Key.Zone == zone) total += pair.Value;
            return total;
        }

        void OnEnable() => GameEvents.PlayerBlackedOut += OnBlackedOut;

        void OnDisable() => GameEvents.PlayerBlackedOut -= OnBlackedOut;

        void OnBlackedOut(Vector3 where, BlackoutCause cause) => Spill(where);

        public void Spill(Vector3 where)
        {
            LastSpillCount = 0;
            var items = collector.Bag.TakeAll();
            if (items.Count == 0) return;
            collector.PlaySound(TrashSounds.Spill);
            collector.RaiseBagChanged();
            SpillPosition = Ground(where, out _, out _);
            var spillZone = GameHud.ZoneAt(where.z);
            var spawned = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var prefab = settings.PrefabFor(items[i]);
                if (!prefab) continue;
                Ground(where + SpillSettings.ScatterOffset(i, items.Count, settings.ScatterRadius), out var surfacePoint, out var surfaceNormal);
                var item = Instantiate(prefab, surfacePoint, Quaternion.identity);
                TrashNaturalPose.PlaceOnSurface(item.transform, surfacePoint, surfaceNormal, i + 17);
                item.Setup(items[i], spillZone, true);
                item.Collected += OnRecovered;
                spilled.Add(item);
                zoneHealthTaken[item] = TakeZoneHealth(spillZone);
                spawned++;
            }
            LastSpillCount = spawned;
            SpillChanged?.Invoke();
        }

        void OnRecovered(TrashItem item)
        {
            item.Collected -= OnRecovered;
            spilled.Remove(item);
            if (zoneHealthTaken.TryGetValue(item, out var taken))
            {
                zoneHealthTaken.Remove(item);
                if (taken > 0f && zones.TryGetValue(item.Zone, out var zone) && zone) zone.Add(taken);
            }
            collector.PlaySound(TrashSounds.Recover);
            if (toast) toast.Show(settings.RecoveredTitle, HasSpill ? settings.RecoveredDetail : settings.AllRecoveredDetail, settings.ToastSeconds, item.Type ? item.Type.Icon : null);
            Recovered?.Invoke(item.Type);
            SpillChanged?.Invoke();
        }

        float TakeZoneHealth(ZoneId zoneId)
        {
            if (!zones.TryGetValue(zoneId, out var zone) || !zone || zone.Settings == null) return 0f;
            var before = zone.Value;
            zone.Add(-zone.Settings.TrashGain);
            return before - zone.Value;
        }

        Vector3 Ground(Vector3 point, out Vector3 surfacePoint, out Vector3 surfaceNormal)
        {
            var count = Physics.RaycastNonAlloc(point + Vector3.up, Vector3.down, hits, settings.MaxDropDistance, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            surfacePoint = point;
            surfaceNormal = Vector3.up;
            var ground = point;
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= best || hit.collider.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<TrashItem>() || hit.collider.transform.root.name.Contains("Dock")) continue;
                best = hit.distance;
                surfacePoint = hit.point;
                surfaceNormal = hit.normal;
                ground = hit.point + Vector3.up * settings.GroundOffset;
            }
            return ground;
        }
    }
}
