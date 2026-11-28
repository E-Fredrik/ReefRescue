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

        public event Action<TrashType, int> Discovered;

        public TrashLogSettings Settings => settings;
        public int FoundCount => found.Count;

        public void Init(TrashLogSettings logSettings, Wallet logWallet)
        {
            settings = logSettings;
            wallet = logWallet;
        }

        public bool IsFound(TrashType type) => type && found.Contains(type);

        public IEnumerable<TrashType> FoundTypes => found;

        public void RestoreFound(TrashType type)
        {
            if (type) found.Add(type);
        }

        public int Record(TrashType type)
        {
            if (!type || !found.Add(type)) return 0;
            var bonus = settings ? settings.Bonus(type.Rarity) : 0;
            if (wallet) wallet.Add(bonus);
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
