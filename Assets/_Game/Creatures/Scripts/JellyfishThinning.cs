using ReefRescue.Core;
using ReefRescue.Reef;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class JellyfishThinning : MonoBehaviour
    {
        [SerializeField] private CreatureStats stats;
        [SerializeField, Range(-1f, 1f)] private float leaveOrder = -1f;

        Renderer[] renderers;
        Behaviour[] behaviours;
        JellyfishSting sting;
        Vector3 fullScale;
        float resolvedLeaveOrder;
        float visibility = 1f;
        bool present = true;
        bool subscribed;
        bool hasZone;
        ZoneId zone;

        public bool IsPresent => present;

        public bool IsVisible => visibility > 0f;

        public float Visibility => visibility;

        public float LeaveThreshold => stats != null ? BloomThinning.LeaveThreshold(resolvedLeaveOrder, stats.JellyfishThinStartHealth, stats.JellyfishThinEndHealth) : float.PositiveInfinity;

        void Awake()
        {
            var parentZone = GetComponentInParent<CreatureZone>();
            Init(stats, parentZone != null, parentZone != null ? parentZone.Zone : default);
        }

        void Start()
        {
            if (!hasZone) return;
            foreach (var zh in FindObjectsByType<ZoneHealth>(FindObjectsInactive.Include))
            {
                if (zh.Zone != zone) continue;
                OnZoneHealthChanged(zone, zh.Value);
                if (!present)
                {
                    visibility = 0f;
                    transform.localScale = Vector3.zero;
                    Show(false);
                }
                break;
            }
        }

        public void Init(CreatureStats creatureStats, bool inZone, ZoneId zoneId)
        {
            stats = creatureStats;
            hasZone = inZone;
            zone = zoneId;
            renderers = GetComponentsInChildren<Renderer>(true);
            sting = GetComponent<JellyfishSting>();
            behaviours = new Behaviour[] { sting, GetComponent<JellyfishDrift>(), GetComponent<Animator>() };
            fullScale = transform.localScale;
            resolvedLeaveOrder = leaveOrder >= 0f ? leaveOrder : BloomThinning.LeaveOrderFrom(transform.position);
            visibility = 1f;
            present = true;
            Subscribe();
        }

        public void SetLeaveOrder(float order)
        {
            leaveOrder = Mathf.Clamp01(order);
            resolvedLeaveOrder = leaveOrder;
        }

        void OnEnable() => Subscribe();

        void OnDisable() => Unsubscribe();

        void Subscribe()
        {
            if (subscribed || !hasZone)
            {
                return;
            }
            GameEvents.ZoneHealthChanged += OnZoneHealthChanged;
            subscribed = true;
        }

        void Unsubscribe()
        {
            if (!subscribed)
            {
                return;
            }
            GameEvents.ZoneHealthChanged -= OnZoneHealthChanged;
            subscribed = false;
        }

        void OnZoneHealthChanged(ZoneId changedZone, float health)
        {
            if (changedZone != zone || stats == null)
            {
                return;
            }
            present = BloomThinning.StaysAt(health, LeaveThreshold);
            if (present)
                Show(true);
            else if (sting != null)
                sting.enabled = false;
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (stats == null)
            {
                return;
            }
            float target = present ? 1f : 0f;
            if (Mathf.Approximately(visibility, target))
            {
                return;
            }
            visibility = Mathf.MoveTowards(visibility, target, deltaTime / Mathf.Max(0.01f, stats.JellyfishFadeSeconds));
            transform.localScale = fullScale * Mathf.SmoothStep(0f, 1f, visibility);
            if (visibility <= 0f)
            {
                Show(false);
            }
        }

        void Show(bool visible)
        {
            foreach (var r in renderers)
            {
                if (r != null)
                {
                    r.enabled = visible;
                }
            }
            foreach (var b in behaviours)
            {
                if (b != null)
                {
                    b.enabled = visible;
                }
            }
        }
    }
}
