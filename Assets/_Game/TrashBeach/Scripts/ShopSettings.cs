using System.Collections.Generic;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Shop Settings")]
    public class ShopSettings : ScriptableObject
    {
        [SerializeField] private ShopUpgrade[] upgrades =
        {
            new ShopUpgrade(UpgradeKind.Tank, "Oxygen tank", new[] { 60f, 75f, 90f, 120f }, new[] { 80, 140, 220 }),
            new ShopUpgrade(UpgradeKind.Bag, "Dive bag", new[] { 6f, 8f, 10f, 12f }, new[] { 60, 120, 200 }),
            new ShopUpgrade(UpgradeKind.Fins, "Fins", new[] { 1f, 1.2f, 1.4f }, new[] { 70, 150 }),
            new ShopUpgrade(UpgradeKind.Torch, "Dive torch", new[] { 0f, 1f }, new[] { 90 }),
            new ShopUpgrade(UpgradeKind.NetCutter, "Net cutter", new[] { 0f, 1f }, new[] { 110 }),
            new ShopUpgrade(UpgradeKind.Armor, "Dive armor", new[] { 0f, 60f }, new[] { 100 }),
            new ShopUpgrade(UpgradeKind.DangerGoggles, "Danger goggles", new[] { 0f, 1f }, new[] { 130 }),
            new ShopUpgrade(UpgradeKind.TrashScanner, "Trash scanner", new[] { 0f, 1f }, new[] { 150 })
        };

        [Header("Armor Repair")]
        [SerializeField] private int armorRepairCost = 40;
        [SerializeField] private string armorRepairLabel = "REPAIR ARMOR";
        [SerializeField] private string armorRepairedTitle = "ARMOR REPAIRED";
        [SerializeField] private string armorRepairedDetail = "Full protection restored";
        [SerializeField] private string ownedLevel = "OWNED";
        [SerializeField] private string repairNeededLevel = "DAMAGED";
        [SerializeField] private string brokenLevel = "BROKEN";

        [Header("Text")]
        [SerializeField] private string prompt = "[E] Open the gear shop";
        [SerializeField] private string eyebrow = "SHOP HUT";
        [SerializeField] private string title = "Gear shop";
        [SerializeField] private string coins = "{0} coins";
        [SerializeField] private string level = "LEVEL {0}";
        [SerializeField] private string maxLevel = "MAX LEVEL";
        [SerializeField] private string detailEyebrow = "UPGRADE";
        [SerializeField] private string buySub = "{0} coins";
        [SerializeField] private string maxedTitle = "FULLY UPGRADED";
        [SerializeField] private string maxedSub = "This gear is at its best.";
        [SerializeField] private string tooPoorTitle = "NEED {0} MORE COINS";
        [SerializeField] private string tooPoorSub = "Sort more trash to earn coins.";

        public IReadOnlyList<ShopUpgrade> Upgrades => upgrades;
        public int ArmorRepairCost => armorRepairCost;
        public string ArmorRepairLabel => armorRepairLabel;
        public string ArmorRepairedTitle => armorRepairedTitle;
        public string ArmorRepairedDetail => armorRepairedDetail;
        public string OwnedLevel => ownedLevel;
        public string RepairNeededLevel => repairNeededLevel;
        public string BrokenLevel => brokenLevel;
        public string Prompt => prompt;
        public string Eyebrow => eyebrow;
        public string Title => title;
        public string DetailEyebrow => detailEyebrow;
        public string MaxedTitle => maxedTitle;
        public string MaxedSub => maxedSub;
        public string TooPoorSub => tooPoorSub;

        public string Coins(int amount) => string.Format(coins, amount.ToString("N0"));
        public string Level(ShopUpgrade upgrade, int current) => upgrade.IsMaxed(current) ? (upgrade.IsOneShot || upgrade.Kind == UpgradeKind.Armor ? ownedLevel : maxLevel) : string.Format(level, current + 1);
        public string BuySub(int cost) => string.Format(buySub, cost);
        public string TooPoorTitle(int shortfall) => string.Format(tooPoorTitle, shortfall);

        public ShopUpgrade Upgrade(UpgradeKind kind)
        {
            foreach (var upgrade in upgrades)
                if (upgrade.Kind == kind) return upgrade;
            return null;
        }

        public static PurchaseState Check(ShopUpgrade upgrade, int current, int balance)
        {
            if (upgrade.IsMaxed(current)) return PurchaseState.Maxed;
            return balance >= upgrade.Cost(current) ? PurchaseState.Ready : PurchaseState.TooPoor;
        }

        public static int Shortfall(ShopUpgrade upgrade, int current, int balance) => Mathf.Max(0, upgrade.Cost(current) - balance);
    }
}
