using UnityEngine;

namespace ReefRescue.Player
{
    public static class UiSounds
    {
        const int SampleRate = 22050;

        static AudioClip click;
        static AudioClip open;
        static AudioClip blip;

        public static AudioClip Click => click ? click : click = Tone("UiClick", 0.06f, 880f, 880f, 0.015f);

        public static AudioClip Open => open ? open : open = Tone("UiOpen", 0.18f, 520f, 1040f, 0.06f);

        public static AudioClip Blip => blip ? blip : blip = Tone("DialogueBlip", 0.09f, 660f, 740f, 0.03f);

        static AudioClip hover;
        static AudioClip select;
        static AudioClip close;
        static AudioClip shopOpen;
        static AudioClip stationOpen;
        static AudioClip logOpen;
        static AudioClip helpOpen;
        static AudioClip boatPanelOpen;
        static AudioClip dialogueOpen;
        static AudioClip mapOpen;
        static AudioClip mapClose;
        static AudioClip objective;
        static AudioClip tutorialStep;
        static AudioClip tourNext;
        static AudioClip chapter;
        static AudioClip captionNext;

        public static AudioClip Hover => hover ? hover : hover = Tone("UiHover", 0.03f, 1400f, 1400f, 0.008f);

        public static AudioClip Select => select ? select : select = Tone("UiSelect", 0.05f, 1175f, 1320f, 0.015f);

        public static AudioClip Close => close ? close : close = Tone("UiClose", 0.12f, 900f, 450f, 0.04f);

        public static AudioClip ShopOpen => shopOpen ? shopOpen : shopOpen = Make("ShopOpen",
            ToneSamples(0.12f, 1319f, 1319f, 0.08f),
            ToneSamples(0.28f, 1760f, 1760f, 0.13f));

        public static AudioClip StationOpen => stationOpen ? stationOpen : stationOpen = Make("StationOpen",
            ToneSamples(0.1f, 160f, 90f, 0.04f),
            ToneSamples(0.09f, 240f, 200f, 0.03f));

        public static AudioClip LogOpen => logOpen ? logOpen : logOpen = Make("TrashLogOpen",
            ToneSamples(0.05f, 700f, 1000f, 0.02f),
            ToneSamples(0.05f, 800f, 1100f, 0.02f),
            ToneSamples(0.08f, 900f, 1250f, 0.03f));

        public static AudioClip HelpOpen => helpOpen ? helpOpen : helpOpen = Make("HelpBookOpen",
            ToneSamples(0.08f, 523f, 523f, 0.05f),
            ToneSamples(0.08f, 659f, 659f, 0.05f),
            ToneSamples(0.2f, 784f, 784f, 0.09f));

        public static AudioClip BoatPanelOpen => boatPanelOpen ? boatPanelOpen : boatPanelOpen = Make("SpeedboatPanelOpen",
            ToneSamples(0.14f, 294f, 294f, 0.1f),
            ToneSamples(0.26f, 392f, 392f, 0.16f));

        public static AudioClip DialogueOpen => dialogueOpen ? dialogueOpen : dialogueOpen = Tone("DialogueOpen", 0.12f, 880f, 1175f, 0.04f);

        public static AudioClip MapOpen => mapOpen ? mapOpen : mapOpen = Make("MapOpen",
            ToneSamples(0.06f, 600f, 900f, 0.02f),
            ToneSamples(0.12f, 900f, 700f, 0.05f));

        public static AudioClip MapClose => mapClose ? mapClose : mapClose = Tone("MapClose", 0.12f, 700f, 420f, 0.05f);

        public static AudioClip Objective => objective ? objective : objective = Make("ObjectiveUpdate",
            ToneSamples(0.1f, 784f, 784f, 0.06f),
            ToneSamples(0.24f, 1175f, 1175f, 0.11f));

        public static AudioClip TutorialStep => tutorialStep ? tutorialStep : tutorialStep = Make("TutorialStep",
            ToneSamples(0.08f, 1047f, 1047f, 0.04f),
            ToneSamples(0.18f, 1568f, 1568f, 0.08f));

        public static AudioClip TourNext => tourNext ? tourNext : tourNext = Tone("HudGuideNext", 0.07f, 988f, 1109f, 0.025f);

        public static AudioClip Chapter => chapter ? chapter : chapter = Make("ChapterBanner",
            ToneSamples(0.13f, 392f, 392f, 0.1f),
            ToneSamples(0.13f, 523f, 523f, 0.1f),
            ToneSamples(0.45f, 784f, 784f, 0.26f));

        public static AudioClip CaptionNext => captionNext ? captionNext : captionNext = Tone("CaptionNext", 0.06f, 740f, 830f, 0.02f);

        public static AudioClip Make(string name, params float[][] parts)
        {
            var samples = RescueSounds.Join(parts);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static float[] ToneSamples(float seconds, float startHz, float endHz, float decaySeconds)
        {
            var samples = new float[Mathf.Max(1, (int)(seconds * SampleRate))];
            var phase = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / SampleRate;
                var progress = (float)i / samples.Length;
                phase += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, progress) / SampleRate;
                var attack = Mathf.Clamp01(t / 0.004f);
                samples[i] = 0.35f * attack * Mathf.Exp(-t / decaySeconds) * Mathf.Sin(phase);
            }
            return samples;
        }

        static AudioClip Tone(string name, float seconds, float startHz, float endHz, float decaySeconds)
        {
            var samples = ToneSamples(seconds, startHz, endHz, decaySeconds);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
