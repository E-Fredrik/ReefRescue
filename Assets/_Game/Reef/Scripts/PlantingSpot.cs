using UnityEngine;

namespace ReefRescue.Reef
{
    public class PlantingSpot : MonoBehaviour
    {
        const float FlySeconds = 0.35f;
        const float SeedScale = 0.25f;

        [SerializeField] private GameObject marker;
        [SerializeField] private Transform fragment;

        float growSeconds;
        float grown;
        float flown = 1f;
        Vector3 flyFrom;
        Vector3 restLocalPosition;

        public bool IsPlanted { get; private set; }

        public static float EaseOutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.4f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        public static float GrowScale(float grown) => Mathf.LerpUnclamped(SeedScale, 1f, EaseOutBack(grown));

        void Update()
        {
            if (!IsPlanted || !fragment || (grown >= 1f && flown >= 1f)) return;
            if (flown < 1f)
            {
                flown = Mathf.MoveTowards(flown, 1f, Time.deltaTime / FlySeconds);
                var rest = fragment.parent ? fragment.parent.TransformPoint(restLocalPosition) : restLocalPosition;
                var eased = 1f - (1f - flown) * (1f - flown);
                fragment.position = Vector3.Lerp(flyFrom, rest, eased) + Vector3.up * Mathf.Sin(flown * Mathf.PI) * 0.15f;
                fragment.localScale = Vector3.one * SeedScale;
                if (flown >= 1f) fragment.localPosition = restLocalPosition;
                return;
            }
            grown = growSeconds > 0f ? Mathf.MoveTowards(grown, 1f, Time.deltaTime / growSeconds) : 1f;
            fragment.localScale = Vector3.one * GrowScale(grown);
        }

        public void Plant(float seconds, Vector3? from = null)
        {
            IsPlanted = true;
            growSeconds = seconds;
            if (marker) marker.SetActive(false);
            if (!fragment) return;
            restLocalPosition = fragment.localPosition;
            if (growSeconds <= 0f)
            {
                grown = 1f;
                flown = 1f;
                fragment.localScale = Vector3.one;
            }
            else
            {
                grown = 0f;
                flown = from.HasValue ? 0f : 1f;
                flyFrom = from ?? fragment.position;
                fragment.localScale = Vector3.one * SeedScale;
                if (from.HasValue) fragment.position = from.Value;
            }
            fragment.gameObject.SetActive(true);
        }
    }
}
