using System;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The chosen <see cref="EffectQuality"/>, kept on the phone with PlayerPrefs (not in the save file, so a new game or a load keeps it).
    /// Starts at High. (효과 품질 설정: 저장 파일과 따로 폰에 기억, 처음은 High)
    /// </summary>
    public static class EffectSettings
    {
        public const string Key = "settings.effects";

        private static bool _loaded;
        private static EffectQuality _quality = EffectQuality.High;

        /// <summary>Called after the choice changes.</summary>
        public static event Action<EffectQuality> Changed;

        public static EffectQuality Quality
        {
            get
            {
                if (!_loaded)
                {
                    _quality = EffectRules.FromStored(PlayerPrefs.GetInt(Key, (int)EffectQuality.High));
                    _loaded = true;
                }
                return _quality;
            }
        }

        /// <summary>Chooses and remembers a quality.</summary>
        public static void Set(EffectQuality quality)
        {
            quality = EffectRules.FromStored((int)quality);
            bool changed = Quality != quality;
            _quality = quality;
            PlayerPrefs.SetInt(Key, (int)quality);
            PlayerPrefs.Save();
            if (changed)
            {
                Changed?.Invoke(quality);
            }
        }

        /// <summary>Forgets the cached value so the next read comes from PlayerPrefs again (tests).</summary>
        public static void Reload() => _loaded = false;
    }
}
