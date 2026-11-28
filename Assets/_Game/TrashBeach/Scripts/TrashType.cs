using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [CreateAssetMenu(menuName = "Reef Rescue/Trash Type")]
    public class TrashType : ScriptableObject
    {
        [SerializeField] private string displayName = "Trash";
        [SerializeField] private Rarity rarity = Rarity.Common;
        [SerializeField] private BinType bin = BinType.Plastic;
        [SerializeField, Min(0)] private int value = 5;
        [SerializeField] private Texture2D silhouette;
        [SerializeField] private Texture2D icon;
        [SerializeField] private TrashSource source = TrashSource.SarisShack;
        [SerializeField, TextArea] private string sourceNote;

        public string DisplayName => displayName;
        public Rarity Rarity => rarity;
        public BinType Bin => bin;
        public int Value => value;
        public Texture2D Silhouette => silhouette;
        public Texture2D Icon => icon;
        public TrashSource Source => source;
        public string SourceNote => sourceNote;
    }
}
