using UnityEngine;

namespace ReefRescue.Player
{
    public static class RescueSounds
    {
        const int SampleRate = 22050;

        static AudioClip whistle;
        static AudioClip register;

        public static AudioClip Whistle => whistle ? whistle : whistle = Clip("RescueWhistle",
            UiSounds.ToneSamples(0.22f, 2600f, 2900f, 0.5f),
            UiSounds.ToneSamples(0.5f, 2900f, 2700f, 0.35f));

        public static AudioClip Register => register ? register : register = Clip("RescueRegister",
            UiSounds.ToneSamples(0.08f, 1500f, 1500f, 0.04f),
            UiSounds.ToneSamples(0.3f, 2000f, 2000f, 0.12f));

        public static float[] Join(params float[][] parts)
        {
            var length = 0;
            foreach (var part in parts) length += part.Length;
            var joined = new float[length];
            var offset = 0;
            foreach (var part in parts)
            {
                part.CopyTo(joined, offset);
                offset += part.Length;
            }
            return joined;
        }

        static AudioClip Clip(string name, params float[][] parts)
        {
            var samples = Join(parts);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
