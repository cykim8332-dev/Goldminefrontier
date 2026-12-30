using System;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The Sound and Music volume steps (percent, <see cref="AudioRules.Levels"/>), kept on the phone with PlayerPrefs like the effect
    /// quality (not in the save file, so a new game or a load keeps them). Both start at 100%. (음량 설정: 저장 파일과 따로 폰에 기억, 처음 100%)
    /// </summary>
    public static class SoundSettings
    {
        public const string SoundKey = "settings.sound";
        public const string MusicKey = "settings.music";

        private static bool _loaded;
        private static int _sound = 100;
        private static int _music = 100;

        /// <summary>Called after either level changes.</summary>
        public static event Action Changed;

        /// <summary>The sound effects level in percent.</summary>
        public static int SoundLevel
        {
            get
            {
                Load();
                return _sound;
            }
        }

        /// <summary>The music level in percent.</summary>
        public static int MusicLevel
        {
            get
            {
                Load();
                return _music;
            }
        }

        /// <summary>Chooses and remembers the sound effects level.</summary>
        public static void SetSound(int level)
        {
            level = AudioRules.FromStored(level);
            bool changed = SoundLevel != level;
            _sound = level;
            PlayerPrefs.SetInt(SoundKey, level);
            PlayerPrefs.Save();
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Chooses and remembers the music level.</summary>
        public static void SetMusic(int level)
        {
            level = AudioRules.FromStored(level);
            bool changed = MusicLevel != level;
            _music = level;
            PlayerPrefs.SetInt(MusicKey, level);
            PlayerPrefs.Save();
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Forgets the cached values so the next read comes from PlayerPrefs again (tests).</summary>
        public static void Reload() => _loaded = false;

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }
            _sound = AudioRules.FromStored(PlayerPrefs.GetInt(SoundKey, 100));
            _music = AudioRules.FromStored(PlayerPrefs.GetInt(MusicKey, 100));
            _loaded = true;
        }
    }
}
