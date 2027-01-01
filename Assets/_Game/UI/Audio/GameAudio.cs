using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Raid;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The game's sound (STEP 125-A, developer decisions): a click for each button press, a bell when a raid is coming, an alarm when the
    /// thieves arrive, a rifle shot for each guard attack and a pistol shot for each thief attack (with the muzzle flash), and one western
    /// guitar tune looping as background music. It only listens to the game's events and reads the combat roster (nothing here changes the
    /// game). World sounds stop while the game is paused; button clicks and the music go on. Game speed does not change the pitch. Volumes
    /// follow <see cref="SoundSettings"/>; copies at once follow <see cref="AudioRules.MaxAtOnce"/>.
    /// (게임 소리: 버튼·습격 예고 종·습격 경보·총소리·배경 음악, 게임을 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        /// <summary>Sources for world sounds: enough for every one at its limit (4 rifle + 4 pistol + bell + alarm).</summary>
        public const int Voices = 10;

        [Header("Clips (set by Tools/Gold Mine Frontier/Set Up Audio)")]
        [SerializeField] private AudioClip _click;
        [SerializeField] private AudioClip _raidWarning;
        [SerializeField] private AudioClip _raidAlarm;
        [SerializeField] private AudioClip _rifleShot;
        [SerializeField] private AudioClip _pistolShot;
        [SerializeField] private AudioClip _music;

        [Header("Volume at 100%")]
        [Range(0f, 1f)] [SerializeField] private float _clickVolume = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float _raidVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float _shotVolume = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float _musicVolume = 0.4f;

        private readonly Dictionary<GameId, long> _lastShot = new Dictionary<GameId, long>();
        private readonly int[] _played = new int[5];
        private AudioSource _ui;
        private AudioSource _musicSource;
        private AudioSource[] _voices;
        private SoundCue[] _voiceCue;
        private EventBus _events;
        private bool _paused;

        /// <summary>The sound player in the open scene (null when there is none).</summary>
        public static GameAudio Current { get; private set; }

        public AudioClip ClickClip => _click;
        public AudioClip RaidWarningClip => _raidWarning;
        public AudioClip RaidAlarmClip => _raidAlarm;
        public AudioClip RifleShotClip => _rifleShot;
        public AudioClip PistolShotClip => _pistolShot;
        public AudioClip MusicClip => _music;
        public AudioSource MusicSource => _musicSource;

        /// <summary>Whether the world sounds are paused now (the game is paused).</summary>
        public bool IsPaused => _paused;

        /// <summary>The last sound that started.</summary>
        public SoundCue LastCue { get; private set; }

        /// <summary>How many times <paramref name="cue"/> has started (tests).</summary>
        public int Played(SoundCue cue) => _played[(int)cue];

        /// <summary>How many copies of a world sound are playing now (clicks are not counted).</summary>
        public int Playing(SoundCue cue)
        {
            int count = 0;
            if (_voices == null)
            {
                return 0;
            }
            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voiceCue[i] == cue && (_voices[i].isPlaying || (_paused && _voices[i].time > 0f)))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>The clip for <paramref name="cue"/>.</summary>
        public AudioClip ClipFor(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Click: return _click;
                case SoundCue.RaidWarning: return _raidWarning;
                case SoundCue.RaidAlarm: return _raidAlarm;
                case SoundCue.RifleShot: return _rifleShot;
                default: return _pistolShot;
            }
        }

        private void Awake()
        {
            _ui = NewSource(false);
            _ui.ignoreListenerPause = true;
            _musicSource = NewSource(true);
            _musicSource.ignoreListenerPause = true;
            _voices = new AudioSource[Voices];
            _voiceCue = new SoundCue[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = NewSource(false);
            }
        }

        private void OnEnable()
        {
            Current = this;
            SoundSettings.Changed += ApplyMusicVolume;
        }

        private void OnDisable()
        {
            SoundSettings.Changed -= ApplyMusicVolume;
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Start()
        {
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (_events != null)
            {
                _events.Subscribe<RaidWarningEvent>(OnRaidWarning);
                _events.Subscribe<RaidStartedEvent>(OnRaidStarted);
                _events.Subscribe<GameStateRestoredEvent>(OnRestored);
            }
            if (_music != null)
            {
                _musicSource.clip = _music;
                ApplyMusicVolume();
                _musicSource.Play();
            }
            RememberShots();
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<RaidWarningEvent>(OnRaidWarning);
                _events.Unsubscribe<RaidStartedEvent>(OnRaidStarted);
                _events.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            }
        }

        private void Update()
        {
            bool paused = Time.timeScale <= 0f;
            if (paused != _paused)
            {
                _paused = paused;
                foreach (AudioSource voice in _voices)
                {
                    if (paused)
                    {
                        voice.Pause();
                    }
                    else
                    {
                        voice.UnPause();
                    }
                }
            }
            if (!_paused)
            {
                UpdateShots();
            }
        }

        /// <summary>Starts <paramref name="cue"/> if the sound is on, the limit allows it and (for world sounds) the game runs; true when it started.</summary>
        public bool Play(SoundCue cue)
        {
            AudioClip clip = ClipFor(cue);
            int level = SoundSettings.SoundLevel;
            if (clip == null || level <= 0 || _voices == null)
            {
                return false;
            }
            float volume = AudioRules.Volume(level);
            if (cue == SoundCue.Click)
            {
                _ui.PlayOneShot(clip, _clickVolume * volume);
                return Started(cue);
            }
            if (_paused || !AudioRules.CanStart(cue, Playing(cue)))
            {
                return false;
            }
            for (int i = 0; i < _voices.Length; i++)
            {
                AudioSource voice = _voices[i];
                if (voice.isPlaying)
                {
                    continue;
                }
                voice.clip = clip;
                voice.volume = (cue == SoundCue.RifleShot || cue == SoundCue.PistolShot ? _shotVolume : _raidVolume) * volume;
                voice.Play();
                _voiceCue[i] = cue;
                return Started(cue);
            }
            return false;
        }

        private bool Started(SoundCue cue)
        {
            _played[(int)cue]++;
            LastCue = cue;
            return true;
        }

        private void OnRaidWarning(RaidWarningEvent e) => Play(SoundCue.RaidWarning);

        private void OnRaidStarted(RaidStartedEvent e) => Play(SoundCue.RaidAlarm);

        private void OnRestored(GameStateRestoredEvent e) => RememberShots();

        private void ApplyMusicVolume()
        {
            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume * AudioRules.Volume(SoundSettings.MusicLevel);
            }
        }

        // each landed attack changes the fighter's attack key once: one shot, like the muzzle flash (CombatLook)
        private void UpdateShots()
        {
            CombatSystem combat = CombatSystem.Current;
            if (combat == null || combat.Roster == null)
            {
                return;
            }
            for (int nUnit = 0; nUnit < combat.Roster.All.Count; nUnit++)
            {
                CombatUnit unit = combat.Roster.All[nUnit];
                if (_lastShot.TryGetValue(unit.Id, out long last) && last != unit.LastAttackKey)
                {
                    Play(unit.Faction == CombatFaction.Ally ? SoundCue.RifleShot : SoundCue.PistolShot);
                }
                _lastShot[unit.Id] = unit.LastAttackKey;
            }
        }

        private void RememberShots()
        {
            _lastShot.Clear();
            CombatSystem combat = CombatSystem.Current;
            if (combat == null || combat.Roster == null)
            {
                return;
            }
            for (int nUnit = 0; nUnit < combat.Roster.All.Count; nUnit++)
            {
                CombatUnit unit = combat.Roster.All[nUnit];
                _lastShot[unit.Id] = unit.LastAttackKey;
            }
        }

        private AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
