using UnityEngine;

namespace ReefRescue.Creatures
{
    public class ArmorDurability
    {
        public float Max { get; private set; }

        public float Current { get; private set; }

        public bool IsOwned { get; private set; }

        public bool IsProtecting => IsOwned && Current > 0f;

        public bool IsBroken => IsOwned && Current <= 0f;

        public float Normalized => Max > 0f ? Current / Max : 0f;

        public ArmorDurability(float max)
        {
            SetMax(max);
        }

        public void SetMax(float max)
        {
            Max = Mathf.Max(0f, max);
            Current = Mathf.Min(Current, Max);
        }

        public void Equip()
        {
            IsOwned = true;
            Current = Max;
        }

        public bool Repair()
        {
            if (!IsOwned || Current >= Max)
            {
                return false;
            }
            Current = Max;
            return true;
        }

        public void Remove()
        {
            IsOwned = false;
            Current = 0f;
        }

        public void Restore(bool owned, float current)
        {
            IsOwned = owned;
            Current = owned ? Mathf.Clamp(current, 0f, Max) : 0f;
        }

        public bool TryBlock(float damage, out bool broke)
        {
            broke = false;
            if (!IsProtecting || damage <= 0f)
            {
                return false;
            }
            Current = Mathf.Max(0f, Current - damage);
            broke = Current <= 0f;
            return true;
        }
    }
}
