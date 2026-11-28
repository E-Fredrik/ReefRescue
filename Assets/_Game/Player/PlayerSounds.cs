using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Player
{
    public static class PlayerSounds
    {
        const int SampleRate = 22050;

        static AudioClip hurt;
        static AudioClip armorBlock;
        static AudioClip sandStep;
        static AudioClip woodStep;
        static AudioClip jump;
        static AudioClip land;
        static AudioClip swimStroke;
        static AudioClip diveSplash;
        static AudioClip surfaceBreach;
        static AudioClip regulatorBubble;
        static AudioClip coralPlant;
        static AudioClip gasp;

        public static AudioClip Hurt => hurt ? hurt : hurt = BuildNoiseToneClip("PlayerHurt", 0.24f, 165f, 75f, 0.08f, 0.28f);
        public static AudioClip ArmorBlock => armorBlock ? armorBlock : armorBlock = RescueClip("ArmorBlock",
            UiSounds.ToneSamples(0.05f, 920f, 1180f, 0.03f),
            UiSounds.ToneSamples(0.14f, 640f, 480f, 0.06f));
        public static AudioClip SandStep => sandStep ? sandStep : sandStep = BuildFilteredNoiseClip("SandStep", 0.09f, 0.14f, 900f);
        public static AudioClip WoodStep => woodStep ? woodStep : woodStep = BuildNoiseToneClip("WoodStep", 0.08f, 190f, 110f, 0.025f, 0.10f);
        public static AudioClip Jump => jump ? jump : jump = BuildNoiseToneClip("PlayerJump", 0.14f, 220f, 420f, 0.06f, 0.08f);
        public static AudioClip Land => land ? land : land = BuildNoiseToneClip("PlayerLand", 0.15f, 130f, 55f, 0.05f, 0.20f);
        public static AudioClip SwimStroke => swimStroke ? swimStroke : swimStroke = BuildFilteredNoiseClip("SwimStroke", 0.28f, 0.18f, 520f);
        public static AudioClip DiveSplash => diveSplash ? diveSplash : diveSplash = BuildSplashClip("DiveSplash", 0.42f, true);
        public static AudioClip SurfaceBreach => surfaceBreach ? surfaceBreach : surfaceBreach = BuildSplashClip("SurfaceBreach", 0.36f, false);
        public static AudioClip RegulatorBubble => regulatorBubble ? regulatorBubble : regulatorBubble = RescueClip("RegulatorBubble",
            UiSounds.ToneSamples(0.05f, 480f, 780f, 0.025f),
            UiSounds.ToneSamples(0.06f, 620f, 1020f, 0.03f));
        public static AudioClip CoralPlant => coralPlant ? coralPlant : coralPlant = RescueClip("CoralPlant",
            UiSounds.ToneSamples(0.08f, 180f, 95f, 0.035f),
            UiSounds.ToneSamples(0.08f, 587f, 587f, 0.04f),
            UiSounds.ToneSamples(0.10f, 880f, 880f, 0.05f),
            UiSounds.ToneSamples(0.22f, 1175f, 1319f, 0.11f));
        public static AudioClip Gasp => gasp ? gasp : gasp = BuildFilteredNoiseClip("RescueGasp", 0.34f, 0.24f, 1100f);

        static AudioClip RescueClip(string name, params float[][] parts)
        {
            var samples = RescueSounds.Join(parts);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildNoiseToneClip(string name, float seconds, float startHz, float endHz, float decay, float noiseMix)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var phase = 0f;
            var seed = (uint)(name.GetHashCode() ^ 0x51F3A1u);
            var lp = 0f;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var p = (float)i / len;
                phase += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, p) / SampleRate;
                var env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t / Mathf.Max(0.005f, decay));
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.25f);
                samples[i] = Mathf.Clamp((Mathf.Sin(phase) * (1f - noiseMix) + lp * noiseMix) * env * 0.45f, -0.8f, 0.8f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildFilteredNoiseClip(string name, float seconds, float gain, float cutoffHz)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var alpha = Mathf.Clamp01((2f * Mathf.PI * cutoffHz / SampleRate) / (1f + 2f * Mathf.PI * cutoffHz / SampleRate));
            var seed = (uint)(name.GetHashCode() ^ 0x9E3779B9u);
            var lp = 0f;
            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += alpha * (white - lp);
                var env = Mathf.Sin(Mathf.PI * p) * Mathf.Exp(-p * 1.4f);
                samples[i] = Mathf.Clamp(lp * env * gain * 2.2f, -0.7f, 0.7f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildSplashClip(string name, float seconds, bool plungeDown)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var seed = (uint)(name.GetHashCode() ^ 0xA341316Cu);
            var lp = 0f;
            var phase = 0f;
            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                var alpha = plungeDown ? Mathf.Lerp(0.32f, 0.06f, p) : Mathf.Lerp(0.14f, 0.36f, p);
                lp += alpha * (white - lp);
                var bubbleHz = plungeDown ? Mathf.Lerp(260f, 110f, p) : Mathf.Lerp(220f, 520f, p);
                phase += 2f * Mathf.PI * bubbleHz / SampleRate;
                var env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t / (seconds * 0.42f));
                samples[i] = Mathf.Clamp((lp * 0.42f + Mathf.Sin(phase) * 0.14f) * env, -0.8f, 0.8f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
