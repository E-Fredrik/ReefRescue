using System;
using UnityEngine;

namespace ReefRescue.Core
{
    public interface IAudioPrefsStore
    {
        bool HasKey(string key);
        float GetFloat(string key, float defaultValue);
        void SetFloat(string key, float value);
        void Save();
    }

    public sealed class PlayerPrefsAudioStore : IAudioPrefsStore
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public float GetFloat(string key, float defaultValue) => PlayerPrefs.GetFloat(key, defaultValue);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    public static class GameAudioSettings
    {
        public const string MasterKey = "ReefRescue.Audio.Master";
        public const string MusicKey = "ReefRescue.Audio.Music";
        public const string SfxKey = "ReefRescue.Audio.Sfx";

        static IAudioPrefsStore store = new PlayerPrefsAudioStore();
        static bool initialized;
        static float masterVolume = 1f;
        static float musicVolume = 1f;
        static float sfxVolume = 1f;

        public static event Action Changed;

        public static float MasterVolume
        {
            get
            {
                EnsureInitialized();
                return masterVolume;
            }
        }

        public static float MusicVolume
        {
            get
            {
                EnsureInitialized();
                return musicVolume;
            }
        }

        public static float SfxVolume
        {
            get
            {
                EnsureInitialized();
                return sfxVolume;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Changed = null;
            initialized = false;
            masterVolume = 1f;
            musicVolume = 1f;
            sfxVolume = 1f;
            store = new PlayerPrefsAudioStore();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;
            masterVolume = store.HasKey(MasterKey) ? Mathf.Clamp01(store.GetFloat(MasterKey, 1f)) : 1f;
            musicVolume = store.HasKey(MusicKey) ? Mathf.Clamp01(store.GetFloat(MusicKey, 1f)) : 1f;
            sfxVolume = store.HasKey(SfxKey) ? Mathf.Clamp01(store.GetFloat(SfxKey, 1f)) : 1f;
            ApplyMasterVolume();
        }

        static void EnsureInitialized()
        {
            if (!initialized) Initialize();
        }

        static void ApplyMasterVolume()
        {
            if (Application.isPlaying)
                AudioListener.volume = masterVolume;
        }

        public static void SetMaster(float value, bool persist = false)
        {
            EnsureInitialized();
            var clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(clamped, masterVolume))
            {
                if (persist) Save();
                return;
            }
            masterVolume = clamped;
            store.SetFloat(MasterKey, masterVolume);
            ApplyMasterVolume();
            if (persist) Save();
            Changed?.Invoke();
        }

        public static void SetMusic(float value, bool persist = false)
        {
            EnsureInitialized();
            var clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(clamped, musicVolume))
            {
                if (persist) Save();
                return;
            }
            musicVolume = clamped;
            store.SetFloat(MusicKey, musicVolume);
            if (persist) Save();
            Changed?.Invoke();
        }

        public static void SetSfx(float value, bool persist = false)
        {
            EnsureInitialized();
            var clamped = Mathf.Clamp01(value);
            if (Mathf.Approximately(clamped, sfxVolume))
            {
                if (persist) Save();
                return;
            }
            sfxVolume = clamped;
            store.SetFloat(SfxKey, sfxVolume);
            if (persist) Save();
            Changed?.Invoke();
        }

        public static void Save()
        {
            EnsureInitialized();
            store.SetFloat(MasterKey, masterVolume);
            store.SetFloat(MusicKey, musicVolume);
            store.SetFloat(SfxKey, sfxVolume);
            store.Save();
        }

        public static void ResetDefaults(bool persist = true)
        {
            EnsureInitialized();
            masterVolume = 1f;
            musicVolume = 1f;
            sfxVolume = 1f;
            ApplyMasterVolume();
            if (persist) Save();
            Changed?.Invoke();
        }

        public static float ScaleMusic(float baseVolume) => Mathf.Clamp01(baseVolume) * MusicVolume;

        public static float ScaleSfx(float baseVolume = 1f) => Mathf.Clamp01(baseVolume) * SfxVolume;

        public static void SetStoreForTest(IAudioPrefsStore testStore)
        {
            store = testStore ?? new PlayerPrefsAudioStore();
            initialized = false;
            masterVolume = 1f;
            musicVolume = 1f;
            sfxVolume = 1f;
        }
    }
}
