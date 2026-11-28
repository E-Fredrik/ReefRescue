using UnityEngine;

namespace ReefRescue.Player
{
    public static class ToolSounds
    {
        const int SampleRate = 22050;

        static AudioClip click;
        static AudioClip snip;
        static AudioClip freed;

        public static AudioClip Click => click ? click : click = Clip("TorchClick", UiSounds.ToneSamples(0.05f, 1800f, 1200f, 0.01f));

        public static AudioClip Snip => snip ? snip : snip = Clip("CutterSnip",
            UiSounds.ToneSamples(0.04f, 3200f, 2400f, 0.008f),
            UiSounds.ToneSamples(0.06f, 2600f, 1400f, 0.012f));

        public static AudioClip Freed => freed ? freed : freed = Clip("NetFreed",
            UiSounds.ToneSamples(0.12f, 520f, 660f, 0.08f),
            UiSounds.ToneSamples(0.12f, 660f, 880f, 0.08f),
            UiSounds.ToneSamples(0.3f, 880f, 1040f, 0.15f));

        static AudioClip Clip(string name, params float[][] parts)
        {
            var length = 0;
            foreach (var part in parts) length += part.Length;
            var samples = new float[length];
            var offset = 0;
            foreach (var part in parts)
            {
                part.CopyTo(samples, offset);
                offset += part.Length;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
