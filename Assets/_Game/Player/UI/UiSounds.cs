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
