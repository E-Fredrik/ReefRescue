using System;
using UnityEngine;

namespace ReefRescue.Core
{
    public static class AmbientAudioSynth
    {
        public const int SampleRate = 22050;

        static AudioClip beachBgm;
        static AudioClip underwaterBgm;
        static AudioClip healedReefBgm;
        static AudioClip surfAmbience;
        static AudioClip underwaterAmbience;
        static AudioClip whaleCall;
        static AudioClip seagullCall;
        static AudioClip rainStorm;
        static AudioClip speedboatEngine;
        static AudioClip zoneHealedSting;
        static AudioClip endingAFanfare;
        static AudioClip endingBCue;

        public static AudioClip BeachBgm => beachBgm ? beachBgm : beachBgm = BuildBeachBgm();
        public static AudioClip UnderwaterBgm => underwaterBgm ? underwaterBgm : underwaterBgm = BuildUnderwaterBgm();
        public static AudioClip HealedReefBgm => healedReefBgm ? healedReefBgm : healedReefBgm = BuildHealedReefBgm();
        public static AudioClip SurfAmbience => surfAmbience ? surfAmbience : surfAmbience = BuildSurfAmbience();
        public static AudioClip UnderwaterAmbience => underwaterAmbience ? underwaterAmbience : underwaterAmbience = BuildUnderwaterAmbience();
        public static AudioClip WhaleCall => whaleCall ? whaleCall : whaleCall = BuildWhaleCall();
        public static AudioClip SeagullCall => seagullCall ? seagullCall : seagullCall = BuildSeagullCall();
        public static AudioClip RainStorm => rainStorm ? rainStorm : rainStorm = BuildRainStorm();
        public static AudioClip SpeedboatEngine => speedboatEngine ? speedboatEngine : speedboatEngine = BuildSpeedboatEngine();
        public static AudioClip ZoneHealedSting => zoneHealedSting ? zoneHealedSting : zoneHealedSting = BuildZoneHealedSting();
        public static AudioClip EndingAFanfare => endingAFanfare ? endingAFanfare : endingAFanfare = BuildEndingAFanfare();
        public static AudioClip EndingBCue => endingBCue ? endingBCue : endingBCue = BuildEndingBCue();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReleaseClips()
        {
            ReleaseClip(ref beachBgm);
            ReleaseClip(ref underwaterBgm);
            ReleaseClip(ref healedReefBgm);
            ReleaseClip(ref surfAmbience);
            ReleaseClip(ref underwaterAmbience);
            ReleaseClip(ref whaleCall);
            ReleaseClip(ref seagullCall);
            ReleaseClip(ref rainStorm);
            ReleaseClip(ref speedboatEngine);
            ReleaseClip(ref zoneHealedSting);
            ReleaseClip(ref endingAFanfare);
            ReleaseClip(ref endingBCue);
        }

        static void ReleaseClip(ref AudioClip clip)
        {
            if (!clip) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(clip);
            else UnityEngine.Object.DestroyImmediate(clip);
            clip = null;
        }

        static AudioClip BuildBeachBgm()
        {
            const float seconds = 16f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.05f * SampleRate);
            var extended = new float[len + fadeSamples];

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

            // Warm soft pad across all 16s + crossfade tail
            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                var bar = Mathf.Min(3, (int)(t / 4f));
                var localT = t - bar * 4f;
                var barEnv = localT <= 4f ? Mathf.Sin(Mathf.PI * (localT / 4f)) : 0f;
                var pad = Mathf.Sin(2f * Mathf.PI * rootHz[bar] * t) * 0.08f * (0.4f + 0.6f * barEnv);
                foreach (var ch in chordHz[bar])
                    pad += Mathf.Sin(2f * Mathf.PI * ch * t) * 0.025f * barEnv;
                extended[i] += pad;
            }

            // Plucked marimba notes (32 eighth notes across 16s)
            for (var n = 0; n < 32; n++)
            {
                var startSample = (int)(n * 0.5f * SampleRate);
                var noteHz = melody[n % melody.Length];
                var noteLen = (int)(0.48f * SampleRate);
                for (var k = 0; k < noteLen; k++)
                {
                    var absIdx = startSample + k;
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.006f) * Mathf.Exp(-nt / 0.16f);
                    var tone = Mathf.Sin(2f * Mathf.PI * noteHz * nt) + 0.25f * Mathf.Sin(4f * Mathf.PI * noteHz * nt);
                    var sample = tone * env * 0.09f;
                    extended[absIdx % len] += sample;
                    if (absIdx >= len && absIdx < extended.Length)
                        extended[absIdx] += sample;
                }
            }

            return CreateClip("BeachBgm", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildUnderwaterBgm()
        {
            const float seconds = 16f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.05f * SampleRate);
            var extended = new float[len + fadeSamples];

            // Serene deep aquatic pentatonic harp arpeggios + warm sine pad
            float[] notes = { 293.66f, 349.23f, 440.00f, 523.25f, 659.25f, 523.25f, 440.00f, 349.23f };
            float[] drone = { 146.83f, 220.00f, 261.63f };

            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                var swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                var pad = 0f;
                foreach (var hz in drone)
                    pad += Mathf.Sin(2f * Mathf.PI * Mathf.Round(hz) * t) * 0.032f;
                extended[i] += pad * swell;
            }

            for (var n = 0; n < 16; n++)
            {
                var startSample = (int)(n * 1.0f * SampleRate);
                var hz = notes[n % notes.Length];
                var noteLen = (int)(1.8f * SampleRate);
                for (var k = 0; k < noteLen; k++)
                {
                    var absIdx = startSample + k;
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.015f) * Mathf.Exp(-nt / 0.55f);
                    var sample = Mathf.Sin(2f * Mathf.PI * hz * nt) * env * 0.085f;
                    extended[absIdx % len] += sample;
                    if (absIdx >= len && absIdx < extended.Length)
                        extended[absIdx] += sample;
                }
            }

            return CreateClip("UnderwaterBgm", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildSurfAmbience()
        {
            const float seconds = 8f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.25f * SampleRate);
            var extended = new float[len + fadeSamples];
            var seed = 0x7F3A9C1Du;
            var lp = 0f;
            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                // Slow wave surge envelope matching 1 cycle per 4s
                var wave = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 4f);
                var alpha = Mathf.Lerp(0.035f, 0.14f, wave);
                lp += alpha * (white - lp);
                extended[i] = Mathf.Clamp(lp * Mathf.Lerp(0.08f, 0.26f, wave), -0.6f, 0.6f);
            }
            return CreateClip("SurfAmbience", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildUnderwaterAmbience()
        {
            const float seconds = 8f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.25f * SampleRate);
            var extended = new float[len + fadeSamples];
            var seed = 0x55AA33CCu;
            var lp = 0f;
            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += 0.025f * (white - lp);
                var rumble = Mathf.Sin(2f * Mathf.PI * 42f * t) * 0.02f;
                extended[i] = Mathf.Clamp(lp * 0.22f + rumble, -0.5f, 0.5f);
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
                    var absIdx = s0 + k;
                    phase += 2f * Mathf.PI * Mathf.Lerp(baseHz, baseHz * 1.9f, (float)k / bLen) / SampleRate;
                    var sample = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * k / bLen) * 0.045f;
                    extended[absIdx % len] += sample;
                    if (absIdx >= len && absIdx < extended.Length)
                        extended[absIdx] += sample;
                }
            }
            return CreateClip("UnderwaterAmbience", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildHealedReefBgm()
        {
            const float seconds = 16f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.06f * SampleRate);
            var extended = new float[len + fadeSamples];

            // Warm fuller major-9th aquatic palette as reef zones heal
            float[] notes = { 523.25f, 659.25f, 783.99f, 987.77f, 1174.66f, 987.77f, 783.99f, 659.25f };
            float[] padFreqs = { 130.81f, 196.00f, 261.63f, 329.63f, 392.00f, 587.33f };

            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                var swell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                var pad = 0f;
                for (var p = 0; p < padFreqs.Length; p++)
                    pad += Mathf.Sin(2f * Mathf.PI * Mathf.Round(padFreqs[p]) * t) * (p < 2 ? 0.036f : 0.020f);
                extended[i] += pad * swell;
            }

            for (var n = 0; n < 32; n++)
            {
                var startSample = (int)(n * 0.5f * SampleRate);
                var hz = notes[n % notes.Length];
                var noteLen = (int)(1.1f * SampleRate);
                for (var k = 0; k < noteLen; k++)
                {
                    var absIdx = startSample + k;
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.01f) * Mathf.Exp(-nt / 0.34f);
                    var tone = Mathf.Sin(2f * Mathf.PI * hz * nt) + 0.2f * Mathf.Sin(4f * Mathf.PI * hz * nt);
                    var sample = tone * env * 0.065f;
                    extended[absIdx % len] += sample;
                    if (absIdx >= len && absIdx < extended.Length)
                        extended[absIdx] += sample;
                }
            }

            return CreateClip("HealedReefBgm", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildWhaleCall()
        {
            const float seconds = 3.5f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            var phase = 0f;
            for (var i = 0; i < len; i++)
            {
                var p = (float)i / len;
                var hz = p < 0.45f
                    ? Mathf.Lerp(118f, 186f, Mathf.Sin(p / 0.45f * Mathf.PI * 0.5f))
                    : Mathf.Lerp(186f, 88f, (p - 0.45f) / 0.55f);
                phase += 2f * Mathf.PI * hz / SampleRate;
                var env = Mathf.Sin(Mathf.PI * p);
                env *= env;
                var voice = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.22f + Mathf.Sin(phase * 3f) * 0.08f;
                buf[i] = Mathf.Clamp(voice * env * 0.42f, -0.7f, 0.7f);
            }
            return CreateClip("WhaleCall", buf);
        }

        static AudioClip BuildSeagullCall()
        {
            const float seconds = 1.1f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            AddGullCry(buf, 0.05f, 0.36f, 1650f, 1280f);
            AddGullCry(buf, 0.48f, 0.48f, 1820f, 1180f);
            return CreateClip("SeagullCall", buf);
        }

        static void AddGullCry(float[] buf, float startSec, float durSec, float f0, float f1)
        {
            var start = (int)(startSec * SampleRate);
            var count = (int)(durSec * SampleRate);
            var phase = 0f;
            for (var k = 0; k < count && start + k < buf.Length; k++)
            {
                var p = (float)k / count;
                var f = Mathf.Lerp(f0, f1, p * p) + 45f * Mathf.Sin(2f * Mathf.PI * 18f * p);
                phase += 2f * Mathf.PI * f / SampleRate;
                var env = Mathf.Sin(Mathf.PI * p);
                buf[start + k] += (Mathf.Sin(phase) * 0.24f + Mathf.Sin(phase * 2f) * 0.08f) * env;
            }
        }

        static AudioClip BuildRainStorm()
        {
            const float seconds = 8f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.3f * SampleRate);
            var extended = new float[len + fadeSamples];
            var seed = 0x91E4B72Du;
            var lp = 0f;
            var lpThunder = 0f;
            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                lp += 0.26f * (white - lp);
                lpThunder += 0.014f * (white - lpThunder);
                var thunderEnv = Mathf.Exp(-Mathf.Abs(t - 2.4f) * 0.9f) + 0.7f * Mathf.Exp(-Mathf.Abs(t - 5.9f) * 1.1f);
                extended[i] = Mathf.Clamp(lp * 0.24f + lpThunder * thunderEnv * 0.65f, -0.75f, 0.75f);
            }
            return CreateClip("RainStorm", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildSpeedboatEngine()
        {
            const float seconds = 4f;
            var len = (int)(seconds * SampleRate);
            var fadeSamples = (int)(0.1f * SampleRate);
            var extended = new float[len + fadeSamples];
            var seed = 0x3C6EF372u;
            var sprayLp = 0f;
            var motorPhase = 0f;
            for (var i = 0; i < extended.Length; i++)
            {
                var t = (float)i / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                var white = ((seed >> 8) / 16777216f) * 2f - 1f;
                // Warm outboard motor rumble + hull water spray
                var lfo = 1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 3.5f * t);
                motorPhase += 2f * Mathf.PI * (58f * lfo) / SampleRate;
                var motor = Mathf.Sin(motorPhase) * 0.14f
                          + Mathf.Sin(motorPhase * 2f) * 0.075f
                          + Mathf.Sin(motorPhase * 3f) * 0.03f
                          + Mathf.Sin(motorPhase * 0.5f) * 0.06f;
                var sprayMod = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 2.25f * t);
                sprayLp += 0.09f * (white - sprayLp);
                var spray = sprayLp * 0.24f * sprayMod;
                extended[i] = Mathf.Clamp(motor + spray, -0.6f, 0.6f);
            }
            return CreateClip("SpeedboatEngine", CrossfadeLoopTailIntoHead(extended, len, fadeSamples));
        }

        static AudioClip BuildZoneHealedSting()
        {
            const float seconds = 2.4f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (var n = 0; n < notes.Length; n++)
            {
                var start = (int)(n * 0.14f * SampleRate);
                var hz = notes[n];
                for (var k = 0; start + k < len; k++)
                {
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.015f) * Mathf.Exp(-nt / 0.85f);
                    buf[start + k] += (Mathf.Sin(2f * Mathf.PI * hz * nt) + 0.22f * Mathf.Sin(4f * Mathf.PI * hz * nt)) * env * 0.15f;
                }
            }
            return CreateClip("ZoneHealedSting", buf);
        }

        static AudioClip BuildEndingAFanfare()
        {
            const float seconds = 5.0f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            float[] melody = { 523.25f, 659.25f, 783.99f, 1046.50f, 987.77f, 1046.50f, 1318.51f };
            float[] times = { 0f, 0.28f, 0.56f, 0.88f, 1.35f, 1.75f, 2.2f };
            for (var n = 0; n < melody.Length; n++)
            {
                var start = (int)(times[n] * SampleRate);
                var hz = melody[n];
                for (var k = 0; start + k < len; k++)
                {
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.012f) * Mathf.Exp(-nt / (n == melody.Length - 1 ? 1.4f : 0.45f));
                    var tone = Mathf.Sin(2f * Mathf.PI * hz * nt) + 0.25f * Mathf.Sin(4f * Mathf.PI * hz * nt);
                    buf[start + k] += tone * env * 0.14f;
                }
            }
            return CreateClip("EndingAFanfare", buf);
        }

        static AudioClip BuildEndingBCue()
        {
            const float seconds = 4.5f;
            var len = (int)(seconds * SampleRate);
            var buf = new float[len];
            float[] notes = { 440f, 523.25f, 493.88f, 392f, 329.63f };
            for (var n = 0; n < notes.Length; n++)
            {
                var start = (int)(n * 0.65f * SampleRate);
                var hz = notes[n];
                for (var k = 0; start + k < len; k++)
                {
                    var nt = (float)k / SampleRate;
                    var env = Mathf.Clamp01(nt / 0.02f) * Mathf.Exp(-nt / 0.9f);
                    buf[start + k] += Mathf.Sin(2f * Mathf.PI * hz * nt) * env * 0.16f;
                }
            }
            return CreateClip("EndingBCue", buf);
        }

        static AudioClip CreateClip(string clipName, float[] buf)
        {
            var clip = AudioClip.Create(clipName, buf.Length, 1, SampleRate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        public static float[] CrossfadeLoopTailIntoHead(float[] extended, int len, int fadeSamples)
        {
            var buf = new float[len];
            Array.Copy(extended, buf, len);
            var count = Mathf.Min(fadeSamples, Mathf.Min(extended.Length - len, len / 4));
            for (var i = 0; i < count; i++)
            {
                var t = (float)i / count;
                buf[i] = Mathf.Lerp(extended[len + i], extended[i], t);
            }
            return buf;
        }

        public static float SampleDeltaAtWrap(AudioClip clip)
        {
            if (!clip || clip.samples < 2) return 0f;
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            return Mathf.Abs(data[0] - data[data.Length - 1]);
        }

        public static bool IsLoopSeamSmooth(AudioClip clip, float maxDelta = 0.06f)
        {
            return SampleDeltaAtWrap(clip) <= maxDelta;
        }
    }
}
