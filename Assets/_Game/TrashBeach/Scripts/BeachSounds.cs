using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public static class BeachSounds
    {
        static AudioClip purchase;
        static AudioClip cantAfford;
        static AudioClip clinicGreeting;
        static AudioClip clinicHeal;
        static AudioClip speedboatLocked;
        static AudioClip quickDump;
        static AudioClip chairSit;
        static AudioClip chairStand;

        public static AudioClip Purchase => purchase ? purchase : purchase = UiSounds.Make("ShopPurchase",
            UiSounds.ToneSamples(0.05f, 2093f, 2093f, 0.02f),
            UiSounds.ToneSamples(0.05f, 2637f, 2637f, 0.02f),
            UiSounds.ToneSamples(0.32f, 3136f, 3136f, 0.14f));

        public static AudioClip CantAfford => cantAfford ? cantAfford : cantAfford = UiSounds.Make("CantAfford",
            UiSounds.ToneSamples(0.1f, 330f, 330f, 0.05f),
            UiSounds.ToneSamples(0.18f, 262f, 247f, 0.08f));

        public static AudioClip ClinicGreeting => clinicGreeting ? clinicGreeting : clinicGreeting = UiSounds.Make("ClinicGreeting",
            UiSounds.ToneSamples(0.16f, 659f, 659f, 0.09f),
            UiSounds.ToneSamples(0.26f, 523f, 523f, 0.13f));

        public static AudioClip ClinicHeal => clinicHeal ? clinicHeal : clinicHeal = UiSounds.Make("ClinicHeal",
            UiSounds.ToneSamples(0.09f, 523f, 540f, 0.06f),
            UiSounds.ToneSamples(0.09f, 659f, 680f, 0.06f),
            UiSounds.ToneSamples(0.09f, 784f, 810f, 0.06f),
            UiSounds.ToneSamples(0.36f, 1047f, 1080f, 0.18f));

        public static AudioClip SpeedboatLocked => speedboatLocked ? speedboatLocked : speedboatLocked = UiSounds.Make("SpeedboatLocked",
            UiSounds.ToneSamples(0.16f, 196f, 196f, 0.12f),
            UiSounds.ToneSamples(0.06f, 0f, 0f, 0.01f),
            UiSounds.ToneSamples(0.24f, 175f, 165f, 0.16f));

        public static AudioClip QuickDump => quickDump ? quickDump : quickDump = UiSounds.Make("QuickDump",
            UiSounds.ToneSamples(0.05f, 420f, 300f, 0.02f),
            UiSounds.ToneSamples(0.05f, 380f, 260f, 0.02f),
            UiSounds.ToneSamples(0.06f, 340f, 220f, 0.025f),
            UiSounds.ToneSamples(0.14f, 1568f, 1760f, 0.05f));

        public static AudioClip ChairSit => chairSit ? chairSit : chairSit = UiSounds.Make("ChairSit",
            UiSounds.ToneSamples(0.12f, 150f, 110f, 0.05f),
            UiSounds.ToneSamples(0.1f, 210f, 170f, 0.04f));

        public static AudioClip ChairStand => chairStand ? chairStand : chairStand = UiSounds.Make("ChairStand",
            UiSounds.ToneSamples(0.1f, 170f, 210f, 0.04f),
            UiSounds.ToneSamples(0.12f, 230f, 280f, 0.05f));
    }
}
