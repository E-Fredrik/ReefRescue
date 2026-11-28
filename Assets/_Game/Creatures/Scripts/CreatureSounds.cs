using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public static class CreatureSounds
    {
        const int SampleRate = 22050;

        static AudioClip pufferPuff;
        static AudioClip pufferHit;
        static AudioClip jellyZap;
        static AudioClip armorBlock;
        static AudioClip armorBreak;
        static AudioClip fishSwimBy;
        static AudioClip radioBeep;

        public static AudioClip PufferPuff => pufferPuff ? pufferPuff : pufferPuff = BuildSwishClip("PufferPuff", 0.34f, 180f, 440f);
        public static AudioClip PufferHit => pufferHit ? pufferHit : pufferHit = BuildImpactClip("PufferHit", 0.26f, 220f, 80f);
        public static AudioClip JellyZap => jellyZap ? jellyZap : jellyZap = BuildZapClip("JellyZap", 0.28f);
        public static AudioClip ArmorBlock => armorBlock ? armorBlock : armorBlock = BuildArmorClangClip("ArmorBlock", 0.22f);
        public static AudioClip ArmorBreak => armorBreak ? armorBreak : armorBreak = BuildArmorBreakClip("ArmorBreak", 0.42f);
        public static AudioClip FishSwimBy => fishSwimBy ? fishSwimBy : fishSwimBy = BuildSwishClip("FishSwimBy", 0.25f, 120f, 280f);
        public static AudioClip RadioBeep => radioBeep ? radioBeep : radioBeep = BuildRadioBeepClip("RadioBeep", 0.38f);

        static AudioClip BuildSwishClip(string name, float seconds, float f0, float f1)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var phase = 0f;
            var seed = 0x13579BDFu;
            var lp = 0f;
            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, p) / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.22f);
                var env = Mathf.Sin(Mathf.PI * p);
                samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.25f + lp * 0.25f) * env, -0.7f, 0.7f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildImpactClip(string name, float seconds, float f0, float f1)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var phase = 0f;
            var seed = 0x2468ACE0u;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var p = (float)i / len;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, p) / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                var snap = white * Mathf.Exp(-t / 0.025f) * 0.35f;
                var thump = Mathf.Sin(phase) * Mathf.Exp(-t / 0.09f) * 0.45f;
                samples[i] = Mathf.Clamp(snap + thump, -0.8f, 0.8f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildZapClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var phase = 0f;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var mod = 640f + 420f * Mathf.Sin(2f * Mathf.PI * 52f * t);
                phase += 2f * Mathf.PI * mod / SampleRate;
                var env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t / 0.11f);
                var square = Mathf.Sign(Mathf.Sin(phase)) * 0.25f;
                samples[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.2f + square) * env, -0.7f, 0.7f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildArmorClangClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t / 0.075f);
                var ring = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.45f
                         + Mathf.Sin(2f * Mathf.PI * 785f * t) * 0.35f
                         + Mathf.Sin(2f * Mathf.PI * 1240f * t) * 0.20f;
                samples[i] = Mathf.Clamp(ring * env * 0.65f, -0.75f, 0.75f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildArmorBreakClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var seed = 0x5A17C931u;
            var phase = 0f;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var p = (float)i / len;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                phase += 2f * Mathf.PI * Mathf.Lerp(420f, 75f, p) / SampleRate;
                var crack = white * Mathf.Exp(-t / 0.045f) * 0.5f;
                var drop = Mathf.Sin(phase) * Mathf.Exp(-t / 0.14f) * 0.45f;
                samples[i] = Mathf.Clamp(crack + drop, -0.8f, 0.8f);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip BuildRadioBeepClip(string name, float seconds)
        {
            var len = Mathf.Max(1, (int)(seconds * SampleRate));
            var samples = new float[len];
            var half = len / 2;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var hz = i < half ? 1050f : 1420f;
                var segP = i < half ? (float)i / half : (float)(i - half) / Mathf.Max(1, len - half);
                var env = Mathf.Sin(Mathf.PI * segP);
                samples[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.25f;
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
