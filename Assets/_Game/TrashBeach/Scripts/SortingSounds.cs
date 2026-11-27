using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.TrashBeach
{
    public static class SortingSounds
    {
        const int SampleRate = 22050;

        static AudioClip chime;
        static AudioClip coin;
        static AudioClip buzz;

        public static AudioClip Chime => chime ? chime : chime = Tone("SortChime", 0.35f, 660f, 1320f, 0.12f);

        public static AudioClip Coin => coin ? coin : coin = Tone("SortCoin", 0.12f, 1568f, 2093f, 0.04f);

        public static AudioClip Buzz => buzz ? buzz : buzz = Tone("SortBuzz", 0.22f, 220f, 165f, 0.09f);

        static AudioClip Tone(string name, float seconds, float startHz, float endHz, float decaySeconds)
        {
            var samples = UiSounds.ToneSamples(seconds, startHz, endHz, decaySeconds);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
