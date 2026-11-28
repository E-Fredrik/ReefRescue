using System;
using System.Collections.Generic;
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

        readonly Dictionary<UpgradeKind, int> levels = new Dictionary<UpgradeKind, int>();

        public event Action<UpgradeKind> Upgraded;

        public ShopSettings Settings => settings;
        public Wallet Wallet => wallet;

        public void Init(ShopSettings shopSettings, Wallet shopWallet)
        {
            settings = shopSettings;
            wallet = shopWallet;
        }

        public int Level(UpgradeKind kind) => levels.TryGetValue(kind, out var current) ? current : 0;

        public PurchaseState Check(UpgradeKind kind) => ShopSettings.Check(settings.Upgrade(kind), Level(kind), wallet.Balance);

        public PurchaseState TryBuy(UpgradeKind kind)
        {
            var state = Check(kind);
            if (state != PurchaseState.Ready) return state;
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
            var clamped = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            levels[kind] = clamped;
            Apply(kind, upgrade.Value(clamped));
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
            }
        }
    }
}
