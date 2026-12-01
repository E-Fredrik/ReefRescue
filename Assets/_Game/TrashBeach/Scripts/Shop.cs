using System;
using System.Collections.Generic;
using ReefRescue.Creatures;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public class Shop : MonoBehaviour
    {
        [SerializeField] private ShopSettings settings;
        [SerializeField] private Wallet wallet;
        [SerializeField] private OxygenTank tank;
        [SerializeField] private SwimController swim;
        [SerializeField] private TrashCollector collector;
        [SerializeField] private DiverTools tools;
        [SerializeField] private Armor armor;
        [SerializeField] private DangerGoggles goggles;

        readonly Dictionary<UpgradeKind, int> levels = new Dictionary<UpgradeKind, int>();

        public event Action<UpgradeKind> Upgraded;

        public ShopSettings Settings => settings;
        public Wallet Wallet => wallet;
        public Armor Armor => armor;
        public bool NeedsArmorRepair => armor && armor.IsOwned && (armor.IsBroken || armor.Durability < armor.MaxDurability - 0.5f);

        void Awake()
        {
            if (swim)
            {
                if (!tools) tools = swim.GetComponent<DiverTools>();
                if (!armor) armor = swim.GetComponent<Armor>();
                if (!goggles) goggles = swim.GetComponent<DangerGoggles>();
            }
        }

        public void Init(ShopSettings shopSettings, Wallet shopWallet)
        {
            settings = shopSettings;
            wallet = shopWallet;
        }

        public void AttachPlayerGear(DiverTools playerTools, Armor playerArmor, DangerGoggles playerGoggles)
        {
            tools = playerTools;
            armor = playerArmor;
            goggles = playerGoggles;
        }

        public int Level(UpgradeKind kind) => levels.TryGetValue(kind, out var current) ? current : 0;

        public int CurrentCost(UpgradeKind kind)
        {
            if (kind == UpgradeKind.Armor && NeedsArmorRepair)
                return settings ? settings.ArmorRepairCost : 40;
            var upgrade = settings ? settings.Upgrade(kind) : null;
            return upgrade != null ? upgrade.Cost(Level(kind)) : 0;
        }

        public PurchaseState Check(UpgradeKind kind)
        {
            if (kind == UpgradeKind.Armor && NeedsArmorRepair)
                return wallet && wallet.Balance >= CurrentCost(kind) ? PurchaseState.Ready : PurchaseState.TooPoor;
            var upgrade = settings ? settings.Upgrade(kind) : null;
            if (upgrade == null) return PurchaseState.Maxed;
            return ShopSettings.Check(upgrade, Level(kind), wallet ? wallet.Balance : 0);
        }

        public PurchaseState TryBuy(UpgradeKind kind)
        {
            var state = Check(kind);
            if (state != PurchaseState.Ready) return state;

            if (kind == UpgradeKind.Armor && NeedsArmorRepair)
            {
                wallet.Charge(CurrentCost(kind));
                armor.Repair();
                Upgraded?.Invoke(kind);
                return PurchaseState.Ready;
            }

            var upgrade = settings.Upgrade(kind);
            var current = Level(kind);
            wallet.Charge(upgrade.Cost(current));
            levels[kind] = current + 1;
            Apply(kind, upgrade.Value(current + 1));
            Upgraded?.Invoke(kind);
            return PurchaseState.Ready;
        }

        public void RestoreLevel(UpgradeKind kind, int level)
        {
            if (!settings) return;
            var upgrade = settings.Upgrade(kind);
            if (upgrade == null)
            {
                if (level > 0) Apply(kind, 1f);
                return;
            }
            var clamped = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            levels[kind] = clamped;
            Apply(kind, upgrade.Value(clamped));
        }

        public void RestoreArmorDurability(bool owned, float durability)
        {
            if (!armor) return;
            levels[UpgradeKind.Armor] = owned ? 1 : 0;
            armor.RestoreDurability(owned, durability);
        }

        void Apply(UpgradeKind kind, float value)
        {
            switch (kind)
            {
                case UpgradeKind.Tank:
                    if (tank) tank.SetCapacity(value);
                    break;
                case UpgradeKind.Bag:
                    if (collector) collector.SetCapacity(Mathf.RoundToInt(value));
                    break;
                case UpgradeKind.Fins:
                    if (swim) swim.SetSpeedMultiplier(value);
                    break;
                case UpgradeKind.Torch:
                    if (tools && value > 0.5f) tools.Give(ToolKind.Torch);
                    break;
                case UpgradeKind.NetCutter:
                    if (tools && value > 0.5f) tools.Give(ToolKind.NetCutter);
                    break;
                case UpgradeKind.Armor:
                    if (armor && value > 0.5f) armor.Equip();
                    break;
                case UpgradeKind.TrashScanner:
                    TrashScanner.SetOwned(value > 0.5f);
                    break;
                case UpgradeKind.DangerGoggles:
                    if (goggles && value > 0.5f) goggles.Equip();
                    break;
            }
        }
    }
}
