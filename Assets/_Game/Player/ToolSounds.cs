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
            MechanicalNoise(0.045f, 55f, 0.27f, 0.38f, 73),
            MechanicalNoise(0.075f, 70f, 0.65f, 0.6f, 89));

        public static AudioClip Freed => freed ? freed : freed = Clip("NetFreed",
            MechanicalNoise(0.23f, 17f, 0.48f, 0.075f, 117));

        static float[] MechanicalNoise(float duration, float decay, float volume, float filter, int seed)
        {
            var random = new System.Random(seed);
            var samples = new float[Mathf.RoundToInt(duration * SampleRate)];
            var filtered = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var time = (float)i / SampleRate;
                var noise = (float)random.NextDouble() * 2f - 1f;
                filtered = Mathf.Lerp(filtered, noise, filter);
                var attack = Mathf.Min(1f, time * 500f);
                var release = Mathf.Min(1f, (duration - time) * 160f);
                samples[i] = filtered * volume * attack * release * Mathf.Exp(-decay * time);
            }
            return samples;
        }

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
