using System.Collections.Generic;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Sorting Settings")]
    public class SortingSettings : ScriptableObject
    {
        [Header("Money")]
        [SerializeField, Min(0)] private int correctBonus = 2;
        [SerializeField, Range(0f, 1f)] private float wrongPayShare = 0.5f;
        [SerializeField, Range(0f, 1f)] private float dumpShare = 0.5f;

        [Header("Reach")]
        [SerializeField] private float stationReach = 3f;
        [SerializeField, Range(0f, 90f)] private float stationAimDegrees = 45f;

        [Header("Prompts")]
        [SerializeField] private string recyclePrompt = "[E] Sort your trash";
        [SerializeField] private string bargePrompt = "[E] Quick dump";
        [SerializeField] private string emptyBagPrompt = "Your bag is empty. Dive for trash first.";

        [Header("Recycling station text")]
        [SerializeField] private string recycleEyebrow = "RECYCLING STATION";
        [SerializeField] private string recycleTitle = "Sort your trash";
        [SerializeField] private string bagCount = "{0} / {1} in bag";
        [SerializeField] private string nextItem = "NEXT ITEM";
        [SerializeField] private string chooseBin = "Choose a bin for this item.";
        [SerializeField] private string allSortedTitle = "All sorted";
        [SerializeField] private string allSortedHint = "Your bag is empty. Time for another dive.";
        [SerializeField] private string correctTitle = "Correct bin";
        [SerializeField] private string wrongTitle = "Not quite";
        [SerializeField] private string coins = "+{0} coins";
        [SerializeField] private string correctDetail = "{0} sorted • Includes {1} bonus coins";
        [SerializeField] private string wrongDetail = "{0} goes in the {1} bin next time • Half pay";

        [Header("Scrap barge text")]
        [SerializeField] private string bargeEyebrow = "SCRAP BARGE";
        [SerializeField] private string bargeTitle = "Quick dump";
        [SerializeField] private string bargeItems = "{0} items in your bag";
        [SerializeField] private string dumpHint = "Dump everything at once.";
        [SerializeField] private string payout = "{0} coins · half price";
        [SerializeField] private string dumpButton = "DUMP ALL {0} ITEMS";
        [SerializeField] private string dumpButtonSub = "Take {0} coins";
        [SerializeField] private string nothingToDump = "Your bag is empty.";
        [SerializeField] private string dumpedTitle = "Bag emptied";
        [SerializeField] private string dumpedDetail = "{0} items left at the barge";

        [Header("Bins")]
        [SerializeField] private BinInfo[] bins =
        {
            new BinInfo(BinType.Plastic, "PLASTIC", "Sun and waves break plastic into tiny microplastics that may never fully go away. (NOAA)", "https://oceanservice.noaa.gov/hazards/marinedebris/plastics-in-the-ocean.html"),
            new BinInfo(BinType.Metal, "METAL", "Recycled drink cans become new cans in less than 60 days. (Aluminum Association)", "https://aluminum.org/news/aluminum-beverage-can-moves-recycling-bin-newly-formed-can-less-60-days"),
            new BinInfo(BinType.Glass, "GLASS", "Glass can be recycled again and again without losing its quality. (O-I Glass)", "https://www.o-i.com/advocating-for-glass/"),
            new BinInfo(BinType.Hazardous, "HAZARDOUS", "Paint and chemicals need special collection: most storm drains flow straight into waterways. (Ohio EPA)", "https://dam.assets.ohio.gov/image/upload/epa.ohio.gov/Portals/41/p2/HouseholdHW.pdf")
        };

        public int CorrectBonus => correctBonus;
        public float StationReach => stationReach;
        public float StationAimDegrees => stationAimDegrees;
        public IReadOnlyList<BinInfo> Bins => bins;
        public string RecycleEyebrow => recycleEyebrow;
        public string RecycleTitle => recycleTitle;
        public string NextItem => nextItem;
        public string ChooseBin => chooseBin;
        public string AllSortedTitle => allSortedTitle;
        public string AllSortedHint => allSortedHint;
        public string CorrectTitle => correctTitle;
        public string WrongTitle => wrongTitle;
        public string BargeEyebrow => bargeEyebrow;
        public string BargeTitle => bargeTitle;
        public string DumpHint => dumpHint;
        public string NothingToDump => nothingToDump;
        public string DumpedTitle => dumpedTitle;

        public string BagCount(int count, int capacity) => string.Format(bagCount, count, capacity);
        public string Coins(int amount) => string.Format(coins, amount);
        public string CorrectDetail(string item, int bonus) => string.Format(correctDetail, item, bonus);
        public string WrongDetail(string item, string rightBin) => string.Format(wrongDetail, item, rightBin);
        public string BargeItems(int count) => string.Format(bargeItems, count);
        public string Payout(int amount) => string.Format(payout, amount);
        public string DumpButton(int count) => string.Format(dumpButton, count);
        public string DumpButtonSub(int amount) => string.Format(dumpButtonSub, amount);
        public string DumpedDetail(int count) => string.Format(dumpedDetail, count);

        public string Prompt(StationKind kind, bool bagEmpty)
        {
            if (bagEmpty) return emptyBagPrompt;
            return kind == StationKind.Barge ? bargePrompt : recyclePrompt;
        }

        public BinInfo Bin(BinType bin)
        {
            foreach (var info in bins)
                if (info.Bin == bin) return info;
            return null;
        }

        public int SortPay(TrashType type, bool correct) => type ? (correct ? type.Value + correctBonus : Mathf.FloorToInt(type.Value * wrongPayShare)) : 0;

        public int DumpPay(IReadOnlyList<TrashType> items)
        {
            var total = 0;
            foreach (var item in items)
                if (item) total += item.Value;
            return Mathf.FloorToInt(total * dumpShare);
        }

        public SortOutcome Sort(Bag bag, BinType chosen)
        {
            if (bag.Count == 0) return default;
            var item = bag.Items[0];
            var correct = item.Bin == chosen;
            bag.Remove(item);
            return new SortOutcome(item, correct, SortPay(item, correct), correct ? correctBonus : 0);
        }

        public int Dump(Bag bag) => DumpPay(bag.TakeAll());
    }
}
