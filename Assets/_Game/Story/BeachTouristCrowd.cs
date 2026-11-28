using System;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Story
{
    public class BeachTouristCrowd : MonoBehaviour
    {
        [SerializeField] private GameObject[] tourists;
        [SerializeField] private float[] ratingThresholds = { 20f, 35f, 50f, 65f, 80f, 90f };

        float currentRating;
        bool forcedShowAll;

        void Start() => ApplyVisibility();

        void OnEnable()
        {
            GameEvents.BeachRatingChanged += OnRatingChanged;
        }

        void OnDisable()
        {
            GameEvents.BeachRatingChanged -= OnRatingChanged;
        }

        public void SetTourists(GameObject[] objs)
        {
            tourists = objs;
            ApplyVisibility();
        }

        void OnRatingChanged(float rating)
        {
            currentRating = rating;
            ApplyVisibility();
        }

        public void ShowAll(bool show)
        {
            forcedShowAll = show;
            ApplyVisibility();
        }

        void ApplyVisibility()
        {
            if (tourists == null) return;
            for (var i = 0; i < tourists.Length; i++)
            {
                if (!tourists[i]) continue;
                var threshold = ratingThresholds != null && i < ratingThresholds.Length ? ratingThresholds[i] : 25f + i * 12f;
                tourists[i].SetActive(forcedShowAll || currentRating >= threshold);
            }
        }
    }
}
