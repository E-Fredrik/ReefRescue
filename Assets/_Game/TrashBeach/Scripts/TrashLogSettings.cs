using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Trash Log Settings")]
    public class TrashLogSettings : ScriptableObject
    {
        [SerializeField] private TrashType[] types = new TrashType[0];
        [SerializeField] private int[] bonusByRarity = { 5, 15, 40, 100 };
        [SerializeField] private string[] rarityNames = { "Common", "Uncommon", "Rare", "Legendary" };
        [SerializeField] private string[] sourceNames = { "Sari's Shack", "The storm drain", "Fishing boats", "Tourists" };

        [Header("Text")]
        [SerializeField] private string eyebrow = "COLLECTION";
        [SerializeField] private string title = "Trash Log";
        [SerializeField] private string foundCount = "{0} / {1} found";
        [SerializeField] private string undiscovered = "Undiscovered";
        [SerializeField] private string undiscoveredHint = "Collect this item to reveal its details.";
        [SerializeField] private string sourceEyebrow = "SOURCE";
        [SerializeField] private string toastEyebrow = "FIRST DISCOVERY";
        [SerializeField] private string toastCoins = "+{0} coins";
        [SerializeField] private string toastFooter = "Added to the Trash Log";
        [SerializeField] private float toastSeconds = 3.5f;

        public IReadOnlyList<TrashType> Types => types;
        public string Eyebrow => eyebrow;
        public string Title => title;
        public string Undiscovered => undiscovered;
        public string UndiscoveredHint => undiscoveredHint;
        public string SourceEyebrow => sourceEyebrow;
        public string ToastEyebrow => toastEyebrow;
        public string ToastFooter => toastFooter;
        public float ToastSeconds => toastSeconds;

        public void SetTypes(TrashType[] logTypes) => types = logTypes;

        public int Bonus(Rarity rarity) => Pick(bonusByRarity, (int)rarity, 0);
        public string RarityName(Rarity rarity) => Pick(rarityNames, (int)rarity, rarity.ToString());
        public string SourceName(TrashSource source) => Pick(sourceNames, (int)source, source.ToString());
        public string FoundCount(int found, int total) => string.Format(foundCount, found, total);
        public string ToastCoins(int coins) => string.Format(toastCoins, coins);

        static T Pick<T>(T[] values, int index, T fallback) => index >= 0 && index < values.Length ? values[index] : fallback;
    }
}
