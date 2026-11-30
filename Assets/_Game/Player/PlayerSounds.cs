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
        static AudioClip surfaceStroke;
        static AudioClip waterWade;
        static AudioClip diveSplash;
        static AudioClip surfaceBreach;
        static AudioClip regulatorBubble;
        static AudioClip coralPlant;
        static AudioClip gasp;

        static AudioClip lowOxygen;

        public static AudioClip LowOxygen => lowOxygen ? lowOxygen : lowOxygen = UiSounds.Make("LowOxygenAlarm",
            UiSounds.ToneSamples(0.12f, 880f, 880f, 0.1f),
            UiSounds.ToneSamples(0.08f, 0f, 0f, 0.01f),
            UiSounds.ToneSamples(0.12f, 880f, 880f, 0.1f));

        public static AudioClip Hurt => hurt ? hurt : hurt = BuildNoiseToneClip("PlayerHurt", 0.24f, 165f, 75f, 0.08f, 0.28f);
        public static AudioClip ArmorBlock => armorBlock ? armorBlock : armorBlock = RescueClip("ArmorBlock",
            UiSounds.ToneSamples(0.05f, 920f, 1180f, 0.03f),
            UiSounds.ToneSamples(0.14f, 640f, 480f, 0.06f));
        public static AudioClip SandStep => sandStep ? sandStep : sandStep = BuildFilteredNoiseClip("SandStep", 0.09f, 0.14f, 900f);
        public static AudioClip WoodStep => woodStep ? woodStep : woodStep = BuildNoiseToneClip("WoodStep", 0.08f, 190f, 110f, 0.025f, 0.10f);
        public static AudioClip Jump => jump ? jump : jump = BuildNoiseToneClip("PlayerJump", 0.14f, 220f, 420f, 0.06f, 0.08f);
        public static AudioClip Land => land ? land : land = BuildNoiseToneClip("PlayerLand", 0.15f, 130f, 55f, 0.05f, 0.20f);
        public static AudioClip SwimStroke => swimStroke ? swimStroke : swimStroke = BuildUnderwaterGlideClip("SwimStroke", 0.48f);
        public static AudioClip SurfaceStroke => surfaceStroke ? surfaceStroke : surfaceStroke = BuildSurfaceStrokeClip("SurfaceStroke", 0.34f);
        public static AudioClip WaterWade => waterWade ? waterWade : waterWade = BuildWaterWadeClip("WaterWade", 0.24f);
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

        static AudioClip BuildUnderwaterGlideClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var seed = (uint)(name.GetHashCode() ^ 0x6B4E913Du);
            var lp1 = 0f;
            var lp2 = 0f;
            var swirlPhase = 0f;
            var bubblePhase = 0f;

            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                var cutoffHz = Mathf.Lerp(175f, 88f, p);
                var alpha = Mathf.Clamp01((2f * Mathf.PI * cutoffHz / SampleRate) / (1f + 2f * Mathf.PI * cutoffHz / SampleRate));
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp1 += alpha * (white - lp1);
                lp2 += alpha * (lp1 - lp2);

                swirlPhase += 2f * Mathf.PI * Mathf.Lerp(68f, 42f, p) / SampleRate;
                var swirl = Mathf.Sin(swirlPhase) * 0.09f;

                var bubbleHz = p < 0.55f ? Mathf.Lerp(280f, 420f, p / 0.55f) : Mathf.Lerp(320f, 490f, (p - 0.55f) / 0.45f);
                bubblePhase += 2f * Mathf.PI * bubbleHz / SampleRate;
                var bubbleEnv = Mathf.Exp(-Mathf.Pow((p - 0.36f) / 0.09f, 2f)) + 0.65f * Mathf.Exp(-Mathf.Pow((p - 0.68f) / 0.08f, 2f));
                var bubble = Mathf.Sin(bubblePhase) * bubbleEnv * 0.055f;

                var bell = Mathf.Sin(Mathf.PI * p);
                var env = bell * bell;
                samples[i] = Mathf.Clamp((lp2 * 2.4f + swirl + bubble) * env * 0.52f, -0.7f, 0.7f);
            }

            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildSurfaceStrokeClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var seed = (uint)(name.GetHashCode() ^ 0x4A91E2F3u);
            var lp = 0f;
            var phase = 0f;

            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                var cutoffHz = p < 0.4f ? Mathf.Lerp(260f, 680f, p / 0.4f) : Mathf.Lerp(680f, 220f, (p - 0.4f) / 0.6f);
                var alpha = Mathf.Clamp01((2f * Mathf.PI * cutoffHz / SampleRate) / (1f + 2f * Mathf.PI * cutoffHz / SampleRate));
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += alpha * (white - lp);

                phase += 2f * Mathf.PI * Mathf.Lerp(210f, 340f, p) / SampleRate;
                var env = Mathf.Sin(Mathf.PI * p) * Mathf.Exp(-p * 0.85f);
                samples[i] = Mathf.Clamp((lp * 0.85f + Mathf.Sin(phase) * 0.05f) * env * 0.55f, -0.7f, 0.7f);
            }

            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildWaterWadeClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var seed = (uint)(name.GetHashCode() ^ 0x1F83D9ABu);
            var lp = 0f;

            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                var cutoffHz = Mathf.Lerp(420f, 180f, p);
                var alpha = Mathf.Clamp01((2f * Mathf.PI * cutoffHz / SampleRate) / (1f + 2f * Mathf.PI * cutoffHz / SampleRate));
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += alpha * (white - lp);

                var env = Mathf.Sin(Mathf.PI * p) * Mathf.Exp(-p * 1.1f);
                samples[i] = Mathf.Clamp(lp * env * 0.58f, -0.7f, 0.7f);
            }

            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
