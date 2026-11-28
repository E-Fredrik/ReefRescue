using UnityEngine;

namespace ReefRescue.Reef
{
    public class ZoneHealthMeter
    {
        const float FullTolerance = 0.001f;

        readonly float trashGain;
        readonly float plantGain;
        int spotsLeft;

        public ZoneHealthMeter(float trashGain, float plantGain, int plantingSpots)
        {
            this.trashGain = trashGain;
            this.plantGain = plantGain;
            spotsLeft = plantingSpots;
        }

        public float Value { get; private set; }

        public bool IsHealed => Value >= 1f;

        float TrashLimit => Mathf.Clamp01(1f - spotsLeft * plantGain);

        public void RemoveTrash() => Set(Mathf.Max(Value, Mathf.Min(Value + trashGain, TrashLimit)));

        public void Add(float amount) => Set(Value + amount);

        public void PlantCoral()
        {
            spotsLeft = Mathf.Max(0, spotsLeft - 1);
            Set(Value + plantGain);
        }

        void Set(float value) => Value = value >= 1f - FullTolerance ? 1f : Mathf.Max(0f, value);
    }
}
