using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class TrashLog : MonoBehaviour
    {
        [SerializeField] private TrashLogSettings settings;
        [SerializeField] private Wallet wallet;

        readonly HashSet<TrashType> found = new HashSet<TrashType>();
        readonly Dictionary<TrashType, int> collectedCounts = new Dictionary<TrashType, int>();

        public event Action<TrashType, int> Discovered;
        public event Action Changed;

        public TrashLogSettings Settings => settings;
        public int FoundCount => found.Count;
        public int TotalCount => settings && settings.Types != null ? settings.Types.Count : 0;

        public void Init(TrashLogSettings logSettings, Wallet logWallet)
        {
            settings = logSettings;
            wallet = logWallet;
            Changed?.Invoke();
        }

        public bool IsFound(TrashType type) => type && found.Contains(type);

        public int GetCollectedCount(TrashType type) => type && collectedCounts.TryGetValue(type, out var count) ? count : 0;

        public IEnumerable<TrashType> FoundTypes => found;

        public void RestoreFound(TrashType type)
        {
            if (!type) return;
            found.Add(type);
            if (!collectedCounts.ContainsKey(type))
                collectedCounts[type] = 1;
            Changed?.Invoke();
        }

        public int Record(TrashType type)
        {
            if (!type) return 0;
            collectedCounts[type] = GetCollectedCount(type) + 1;
            if (!found.Add(type))
            {
                Changed?.Invoke();
                return 0;
            }
            var bonus = settings ? settings.Bonus(type.Rarity) : 0;
            if (wallet) wallet.Add(bonus);
            Changed?.Invoke();
            Discovered?.Invoke(type, bonus);
            return bonus;
        }

        public IReadOnlyCollection<TrashSource> GetFoundSources()
        {
            var sources = new HashSet<TrashSource>();
            foreach (var type in found) sources.Add(type.Source);
            return sources;
        }
    }
}
