using System;
using ReefRescue.Core;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    [Serializable]
    public class BinInfo
    {
        [SerializeField] private BinType bin;
        [SerializeField] private string label;
        [SerializeField] private Texture2D icon;
        [SerializeField, TextArea] private string fact;
        [SerializeField] private string factSource;

        public BinInfo(BinType bin, string label, string fact, string factSource)
        {
            this.bin = bin;
            this.label = label;
            this.fact = fact;
            this.factSource = factSource;
        }

        public BinType Bin => bin;
        public string Label => label;
        public Texture2D Icon => icon;
        public string Fact => fact;
        public string FactSource => factSource;
    }
}
