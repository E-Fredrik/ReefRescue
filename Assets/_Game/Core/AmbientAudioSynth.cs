using UnityEngine;

namespace ReefRescue.Core
{
    public static class AmbientAudioSynth
    {
        public const int SampleRate = 22050;

        static AudioClip beachBgm;
        static AudioClip underwaterBgm;
        static AudioClip surfAmbience;
        static AudioClip underwaterAmbience;

        public static AudioClip BeachBgm => beachBgm ? beachBgm : beachBgm = BuildBeachBgm();
        public static AudioClip UnderwaterBgm => underwaterBgm ? underwaterBgm : underwaterBgm = BuildUnderwaterBgm();
        public static AudioClip SurfAmbience => surfAmbience ? surfAmbience : surfAmbience = BuildSurfAmbience();
        public static AudioClip UnderwaterAmbience => underwaterAmbience ? underwaterAmbience : underwaterAmbience = BuildUnderwaterAmbience();

        static AudioClip BuildBeachBgm()
        {
            const float seconds = 16f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];

            // Warm coastal marimba/kalimba melody over 4-bar C maj7 -> A min7 -> F maj7 -> G6 loop
            float[] rootHz = { 130.81f, 110.00f, 87.31f, 98.00f };
            float[][] chordHz =
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 196.00f, 246.94f, 293.66f, 329.63f }
            };
            float[] melody = { 523.25f, 659.25f, 783.99f, 659.25f, 587.33f, 523.25f, 440.00f, 392.00f,
                               349.23f, 440.00f, 523.25f, 659.25f, 587.33f, 493.88f, 440.00f, 392.00f };

            // Warm soft pad across all 16s (seamless integer cycles)
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var bar = Mathf.Min(3, (int)(t / 4f));
                var localT = t - bar * 4f;
                var barEnv = Mathf.Sin(Mathf.PI * (localT / 4f));
                var pad = Mathf.Sin(2f * Mathf.PI * rootHz[bar] * t) * 0.08f * (0.4f + 0.6f * barEnv);
                foreach (var ch in chordHz[bar])
                    pad += Mathf.Sin(2f * Mathf.PI * ch * t) * 0.025f * barEnv;
                buf[i] += pad;
            }

            // Plucked marimba notes (32 eighth notes across 16s)
            for (var n = 0; n < 32; n++)
            {
                var startSample = (int)(n * 0.5f * SampleRate);
                var noteHz = melody[n % melody.Length];
                var noteLen = (int)(0.48f * SampleRate);
                for (var k = 0; k < noteLen; k++)
                {
                    var idx = (startSample + k) % len;
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.006f) * Mathf.Exp(-nt / 0.16f);
                    var tone = Mathf.Sin(2f * Mathf.PI * noteHz * nt) + 0.25f * Mathf.Sin(4f * Mathf.PI * noteHz * nt);
                    buf[idx] += tone * env * 0.09f;
                }
            }

            CrossfadeLoopEdges(buf, (int)(0.05f * SampleRate));
            var clip = AudioClip.Create("BeachBgm", len, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static AudioClip BuildUnderwaterBgm()
        {
            const float seconds = 16f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];

            // Serene deep aquatic pentatonic harp arpeggios + warm sine pad
            float[] notes = { 293.66f, 349.23f, 440.00f, 523.25f, 659.25f, 523.25f, 440.00f, 349.23f };
            float[] drone = { 146.83f, 220.00f, 261.63f };

            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                var swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                var pad = 0f;
                foreach (var hz in drone)
                    pad += Mathf.Sin(2f * Mathf.PI * Mathf.Round(hz) * t) * 0.032f;
                buf[i] += pad * swell;
            }

            for (var n = 0; n < 16; n++)
            {
                var startSample = (int)(n * 1.0f * SampleRate);
                var hz = notes[n % notes.Length];
                var noteLen = (int)(1.8f * SampleRate);
                for (var k = 0; k < noteLen; k++)
                {
                    var idx = (startSample + k) % len;
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.015f) * Mathf.Exp(-nt / 0.55f);
                    buf[idx] += Mathf.Sin(2f * Mathf.PI * hz * nt) * env * 0.085f;
                }
            }

            CrossfadeLoopEdges(buf, (int)(0.05f * SampleRate));
            var clip = AudioClip.Create("UnderwaterBgm", len, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static AudioClip BuildSurfAmbience()
        {
            const float seconds = 8f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            var seed = 0x7F3A9C1Du;
            var lp = 0f;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                // Slow wave surge envelope matching 1 cycle per 4s
                var wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 4f);
                var alpha = Mathf.Lerp(0.035f, 0.14f, wave);
                lp += alpha * (white - lp);
                buf[i] = Mathf.Clamp(lp * Mathf.Lerp(0.08f, 0.26f, wave), -0.6f, 0.6f);
            }
            CrossfadeLoopEdges(buf, (int)(0.25f * SampleRate));
            var clip = AudioClip.Create("SurfAmbience", len, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static AudioClip BuildUnderwaterAmbience()
        {
            const float seconds = 8f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            var seed = 0x55AA33CCu;
            var lp = 0f;
            for (var i = 0; i < len; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += 0.025f * (white - lp);
                var rumble = Mathf.Sin(2f * Mathf.PI * 42f * t) * 0.02f;
                buf[i] = Mathf.Clamp(lp * 0.22f + rumble, -0.5f, 0.5f);
            }
            // Sprinkle soft gentle ambient bubbles
            for (var b = 0; b < 7; b++)
            {
                var s0 = (int)((b * 1.12f + 0.3f) * SampleRate);
                var baseHz = 360f + (b % 3) * 140f;
                var bLen = (int)(0.12f * SampleRate);
                var phase = 0f;
                for (var k = 0; k < bLen; k++)
                {
                    var idx = (s0 + k) % len;
                    var nt = (float)k / SampleRate;
                    phase += 2f * Mathf.PI * Mathf.Lerp(baseHz, baseHz * 1.9f, (float)k / bLen) / SampleRate;
                    buf[idx] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * k / bLen) * 0.045f;
                }
            }
            CrossfadeLoopEdges(buf, (int)(0.25f * SampleRate));
            var clip = AudioClip.Create("UnderwaterAmbience", len, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static void CrossfadeLoopEdges(float[] buf, int fadeSamples)
        {
            var count = Mathf.Min(fadeSamples, buf.Length / 4);
            for (var i = 0; i < count; i++)
            {
                var t = (float)i / count;
                var head = buf[i];
                var tail = buf[buf.Length - count + i];
                buf[i] = Mathf.Lerp(tail, head, t);
                buf[buf.Length - count + i] = Mathf.Lerp(tail, head, 1f - t);
            }
        }
    }
}
