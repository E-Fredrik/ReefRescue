using System;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class Armor : MonoBehaviour
    {
        [SerializeField] private CreatureStats stats;
        [SerializeField] private bool equipOnStart;

        ArmorDurability durability = new ArmorDurability(0f);

        public event Action<float> Blocked;

        public event Action Broke;

        public event Action Changed;

        public bool IsOwned => durability.IsOwned;

        public bool IsProtecting => durability.IsProtecting;

        public bool IsBroken => durability.IsBroken;

        public float Durability => durability.Current;

        public float MaxDurability => durability.Max;

        public float Normalized => durability.Normalized;

        void Awake() => Init(stats);

        public void Init(CreatureStats creatureStats)
        {
            stats = creatureStats;
            durability = new ArmorDurability(stats != null ? stats.ArmorMaxDurability : 0f);
            if (equipOnStart)
            {
                durability.Equip();
            }
            Changed?.Invoke();
        }

        public void Equip()
        {
            durability.Equip();
            Changed?.Invoke();
        }

        public bool Repair()
        {
            bool repaired = durability.Repair();
            if (repaired)
            {
                Changed?.Invoke();
            }
            return repaired;
        }

        public void Remove()
        {
            durability.Remove();
            Changed?.Invoke();
        }

        public void RestoreDurability(bool owned, float current)
        {
            durability.Restore(owned, current);
            Changed?.Invoke();
        }

        public bool TryBlock(float damage)
        {
            if (!durability.TryBlock(damage, out bool broke))
            {
                return false;
            }
            if (Application.isPlaying)
                AudioSource.PlayClipAtPoint(broke ? CreatureSounds.ArmorBreak : CreatureSounds.ArmorBlock, transform.position, GameAudioSettings.ScaleSfx(0.8f));
            Blocked?.Invoke(damage);
            if (broke)
            {
                Broke?.Invoke();
            }
            Changed?.Invoke();
            return true;
        }
    }
}
