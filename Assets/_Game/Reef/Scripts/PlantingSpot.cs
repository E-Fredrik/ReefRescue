using UnityEngine;

namespace ReefRescue.Reef
{
    public class PlantingSpot : MonoBehaviour
    {
        [SerializeField] private GameObject marker;
        [SerializeField] private Transform fragment;

        float growSeconds;
        float grown;

        public bool IsPlanted { get; private set; }

        void Update()
        {
            if (!IsPlanted || grown >= 1f) return;
            grown = growSeconds > 0f ? Mathf.MoveTowards(grown, 1f, Time.deltaTime / growSeconds) : 1f;
            fragment.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, grown);
        }

        public void Plant(float seconds)
        {
            IsPlanted = true;
            growSeconds = seconds;
            if (marker) marker.SetActive(false);
            if (!fragment) return;
            if (growSeconds <= 0f)
            {
                grown = 1f;
                fragment.localScale = Vector3.one;
            }
            else
            {
                grown = 0f;
                fragment.localScale = Vector3.zero;
            }
            fragment.gameObject.SetActive(true);
        }
    }
}
