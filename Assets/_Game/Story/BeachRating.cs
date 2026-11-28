using System.Collections.Generic;
using ReefRescue.Core;
using ReefRescue.TrashBeach;
using UnityEngine;

namespace ReefRescue.Story
{
    public class BeachRatingMeter
    {
        public float Value { get; private set; }

        public BeachRatingMeter(float initial = 0f)
        {
            Value = Mathf.Clamp(initial, 0f, GameEvents.MaxBeachRating);
        }

        public float Add(float delta)
        {
            Value = Mathf.Clamp(Value + delta, 0f, GameEvents.MaxBeachRating);
            return Value;
        }

        public void Set(float value) => Value = Mathf.Clamp(value, 0f, GameEvents.MaxBeachRating);

        public bool CanFundPelangiPlan(float minRating = 60f) => Value >= minRating;
    }

    public class BeachRating : MonoBehaviour
    {
        [SerializeField] private StoryTuning tuning;
        [SerializeField] private TrashSpill spill;

        BeachRatingMeter meter;
        readonly HashSet<ZoneId> healedZonesRewarded = new HashSet<ZoneId>();
        bool turtleRewarded;

        public float Value => meter != null ? meter.Value : 0f;

        void Awake()
        {
            meter = new BeachRatingMeter(0f);
        }

        void Start() => GameEvents.RaiseBeachRatingChanged(Value);

        void OnEnable()
        {
            GameEvents.TrashSorted += OnTrashSorted;
            GameEvents.TrashDumped += OnTrashDumped;
            GameEvents.ZoneHealed += OnZoneHealed;
            GameEvents.TurtleFreed += OnTurtleFreed;
            if (spill) spill.Recovered += OnSpilledRecovered;
        }

        void OnDisable()
        {
            GameEvents.TrashSorted -= OnTrashSorted;
            GameEvents.TrashDumped -= OnTrashDumped;
            GameEvents.ZoneHealed -= OnZoneHealed;
            GameEvents.TurtleFreed -= OnTurtleFreed;
            if (spill) spill.Recovered -= OnSpilledRecovered;
        }

        public void Configure(StoryTuning storyTuning, TrashSpill trashSpill)
        {
            tuning = storyTuning;
            if (spill != trashSpill)
            {
                if (spill && enabled) spill.Recovered -= OnSpilledRecovered;
                spill = trashSpill;
                if (spill && enabled) spill.Recovered += OnSpilledRecovered;
            }
        }

        public void Restore(float rating)
        {
            if (meter == null) meter = new BeachRatingMeter();
            meter.Set(rating);
            GameEvents.RaiseBeachRatingChanged(Value);
        }

        public void RestoreRewardedZones(IEnumerable<ZoneId> rewardedZones, bool isTurtleFreed = false)
        {
            healedZonesRewarded.Clear();
            if (rewardedZones != null)
            {
                foreach (var z in rewardedZones)
                    healedZonesRewarded.Add(z);
            }
            turtleRewarded = isTurtleFreed;
        }

        public void RestoreRewardedZones(bool isTurtleFreed, params ZoneId[] rewardedZones) =>
            RestoreRewardedZones((IEnumerable<ZoneId>)rewardedZones, isTurtleFreed);

        public void ApplyRainSetback()
        {
            var delta = tuning ? tuning.RainSetbackRating : -10f;
            AddRating(delta);
        }

        void OnTrashSorted(BinType bin, bool correct)
        {
            if (!correct) return;
            AddRating(tuning ? tuning.CorrectSortRating : 3f);
        }

        void OnTrashDumped(int count)
        {
            if (count <= 0) return;
            var per = tuning ? tuning.QuickDumpRatingPerItem : -3f;
            AddRating(per * count);
        }

        void OnZoneHealed(ZoneId zone)
        {
            if (!healedZonesRewarded.Add(zone)) return;
            AddRating(tuning ? tuning.ZoneHealedRating : 15f);
        }

        void OnTurtleFreed()
        {
            if (turtleRewarded) return;
            turtleRewarded = true;
            AddRating(tuning ? tuning.TurtleFreedRating : 15f);
        }

        void OnSpilledRecovered(TrashType type)
        {
            AddRating(tuning ? tuning.SpilledRecoveredRating : 2f);
        }

        public void AddRating(float delta)
        {
            if (meter == null) meter = new BeachRatingMeter();
            var prev = meter.Value;
            var next = meter.Add(delta);
            if (!Mathf.Approximately(prev, next))
                GameEvents.RaiseBeachRatingChanged(next);
        }
    }
}
