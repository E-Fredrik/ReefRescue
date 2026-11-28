using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class JellyfishThinning : MonoBehaviour
    {
        [SerializeField] private CreatureStats stats;
        [SerializeField, Range(-1f, 1f)] private float leaveOrder = -1f;

        Renderer[] renderers;
        Behaviour[] behaviours;
        Vector3 fullScale;
        float visibility = 1f;
        bool present = true;
        bool subscribed;
        bool hasZone;
        ZoneId zone;

        public bool IsPresent => present;

        public bool IsVisible => visibility > 0f;

        public float Visibility => visibility;

        public float LeaveThreshold => stats != null ? BloomThinning.LeaveThreshold(LeaveOrder, stats.JellyfishThinStartHealth, stats.JellyfishThinEndHealth) : float.PositiveInfinity;

        float LeaveOrder => leaveOrder >= 0f ? leaveOrder : BloomThinning.LeaveOrderFrom(transform.position);

        void Awake()
        {
            var parentZone = GetComponentInParent<CreatureZone>();
            Init(stats, parentZone != null, parentZone != null ? parentZone.Zone : default);
        }

        public void Init(CreatureStats creatureStats, bool inZone, ZoneId zoneId)
        {
            stats = creatureStats;
            hasZone = inZone;
            zone = zoneId;
            renderers = GetComponentsInChildren<Renderer>(true);
            behaviours = new Behaviour[] { GetComponent<JellyfishSting>(), GetComponent<JellyfishDrift>(), GetComponent<Animator>() };
            fullScale = transform.localScale;
            visibility = 1f;
            present = true;
            Subscribe();
        }

        public void SetLeaveOrder(float order)
        {
            leaveOrder = Mathf.Clamp01(order);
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
            {
                Show(true);
            }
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
