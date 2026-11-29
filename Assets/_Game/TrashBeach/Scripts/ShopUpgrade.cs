using System;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [Serializable]
    public class ShopUpgrade
    {
        [SerializeField] private UpgradeKind kind;
        [SerializeField] private string title;
        [SerializeField] private string tagline;
        [SerializeField] private string description;
        [SerializeField] private string statLabel;
        [SerializeField] private string statFormat = "{0}";
        [SerializeField] private string buyLabel;
        [SerializeField] private string boughtTitle;
        [SerializeField] private string boughtDetail;
        [SerializeField] private string ownedStatText = "Equipped";
        [SerializeField] private string unownedStatText = "Not owned";
        [SerializeField] private Texture2D icon;
        [SerializeField] private float[] values = { 1f };
        [SerializeField] private int[] costs = new int[0];

        public ShopUpgrade(UpgradeKind kind, string title, float[] values, int[] costs)
        {
            this.kind = kind;
            this.title = title;
            this.values = values;
            this.costs = costs;
        }

        public UpgradeKind Kind => kind;
        public string Title => title;
        public string Tagline => tagline;
        public string Description => description;
        public string StatLabel => statLabel;
        public string BuyLabel => buyLabel;
        public string BoughtTitle => boughtTitle;
        public string BoughtDetail => boughtDetail;
        public Texture2D Icon => icon;
        public int MaxLevel => Mathf.Min(values.Length - 1, costs.Length);
        public bool IsOneShot => MaxLevel == 1 && values.Length == 2 && Mathf.Approximately(values[0], 0f) && Mathf.Approximately(values[1], 1f);

        public bool IsMaxed(int level) => level >= MaxLevel;
        public int Cost(int level) => IsMaxed(level) ? 0 : costs[Mathf.Max(0, level)];
        public float Value(int level) => values[Mathf.Clamp(level, 0, values.Length - 1)];
        public string Stat(int level)
        {
            if (IsOneShot || (level <= 0 && Mathf.Approximately(Value(0), 0f)))
                return level > 0 ? ownedStatText : unownedStatText;
            return string.Format(statFormat, Value(level));
        }
    }
}
