using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public static class TrashSounds
    {
        const int SampleRate = 22050;

        static AudioClip plastic;
        static AudioClip metal;
        static AudioClip glass;
        static AudioClip hazardous;
        static AudioClip bagFull;
        static AudioClip spill;
        static AudioClip recover;
        static AudioClip discoveryCommon;
        static AudioClip discoveryUncommon;
        static AudioClip discoveryRare;
        static AudioClip discoveryLegendary;

        public static AudioClip Pickup(BinType bin) => bin switch
        {
            BinType.Metal => metal ? metal : metal = Clip("PickupMetal",
                UiSounds.ToneSamples(0.04f, 1760f, 1680f, 0.02f),
                UiSounds.ToneSamples(0.16f, 2640f, 2480f, 0.06f)),
            BinType.Glass => glass ? glass : glass = Clip("PickupGlass",
                UiSounds.ToneSamples(0.05f, 2093f, 2217f, 0.025f),
                UiSounds.ToneSamples(0.18f, 3136f, 2960f, 0.07f)),
            BinType.Hazardous => hazardous ? hazardous : hazardous = Clip("PickupHazardous",
                UiSounds.ToneSamples(0.09f, 280f, 180f, 0.04f),
                UiSounds.ToneSamples(0.09f, 440f, 330f, 0.04f)),
            _ => plastic ? plastic : plastic = Clip("PickupPlastic",
                UiSounds.ToneSamples(0.05f, 520f, 840f, 0.02f),
                UiSounds.ToneSamples(0.07f, 920f, 1180f, 0.03f))
        };

        public static AudioClip BagFull => bagFull ? bagFull : bagFull = Clip("TrashBagFull",
            UiSounds.ToneSamples(0.09f, 240f, 190f, 0.04f),
            UiSounds.ToneSamples(0.14f, 185f, 140f, 0.06f));

        public static AudioClip Spill => spill ? spill : spill = Clip("TrashSpill",
            UiSounds.ToneSamples(0.06f, 680f, 540f, 0.025f),
            UiSounds.ToneSamples(0.06f, 520f, 400f, 0.025f),
            UiSounds.ToneSamples(0.07f, 380f, 280f, 0.03f),
            UiSounds.ToneSamples(0.12f, 260f, 160f, 0.05f));

        public static AudioClip Recover => recover ? recover : recover = Clip("TrashRecover",
            UiSounds.ToneSamples(0.07f, 660f, 880f, 0.03f),
            UiSounds.ToneSamples(0.13f, 880f, 1175f, 0.05f));

        public static AudioClip Discovery(Rarity rarity) => rarity switch
        {
            Rarity.Uncommon => discoveryUncommon ? discoveryUncommon : discoveryUncommon = Clip("DiscoveryUncommon",
                UiSounds.ToneSamples(0.10f, 587f, 587f, 0.05f),
                UiSounds.ToneSamples(0.12f, 740f, 740f, 0.06f),
                UiSounds.ToneSamples(0.22f, 880f, 932f, 0.11f)),
            Rarity.Rare => discoveryRare ? discoveryRare : discoveryRare = Clip("DiscoveryRare",
                UiSounds.ToneSamples(0.10f, 587f, 587f, 0.05f),
                UiSounds.ToneSamples(0.10f, 740f, 740f, 0.05f),
                UiSounds.ToneSamples(0.12f, 880f, 880f, 0.06f),
                UiSounds.ToneSamples(0.28f, 1175f, 1245f, 0.14f)),
            Rarity.Legendary => discoveryLegendary ? discoveryLegendary : discoveryLegendary = Clip("DiscoveryLegendary",
                UiSounds.ToneSamples(0.10f, 523f, 523f, 0.05f),
                UiSounds.ToneSamples(0.10f, 659f, 659f, 0.05f),
                UiSounds.ToneSamples(0.12f, 784f, 784f, 0.06f),
                UiSounds.ToneSamples(0.14f, 1047f, 1047f, 0.07f),
                UiSounds.ToneSamples(0.36f, 1319f, 1397f, 0.18f)),
            _ => discoveryCommon ? discoveryCommon : discoveryCommon = Clip("DiscoveryCommon",
                UiSounds.ToneSamples(0.10f, 587f, 587f, 0.05f),
                UiSounds.ToneSamples(0.20f, 880f, 880f, 0.10f))
        };

        static AudioClip Clip(string name, params float[][] parts)
        {
            var samples = RescueSounds.Join(parts);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
