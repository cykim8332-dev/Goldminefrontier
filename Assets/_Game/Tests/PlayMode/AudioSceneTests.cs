using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 125-A sound in the real scene: the Audio object has every clip, every button carries the click and the music loops; pressing a
    /// button clicks (not when it cannot be pressed, not at Sound 0%); a raid warning rings the bell and the raid start sounds the alarm; a
    /// guard's shot is a rifle and a thief's a pistol; pausing stops world sounds but not clicks or music; the Stats window's Sound and Music
    /// buttons go 100% → 50% → 0% and Music 0% silences the music. (소리 장면 테스트: 연결·버튼·습격·총소리·일시정지·음량 버튼)
    /// </summary>
    public class AudioSceneTests
    {
        private GameAudio _audio;
        private bool _hadSound, _hadMusic;
        private int _oldSound, _oldMusic;
        private long _attackKey = 2_000_000_000L;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _hadSound = PlayerPrefs.HasKey(SoundSettings.SoundKey);
            _hadMusic = PlayerPrefs.HasKey(SoundSettings.MusicKey);
            _oldSound = PlayerPrefs.GetInt(SoundSettings.SoundKey, 100);
            _oldMusic = PlayerPrefs.GetInt(SoundSettings.MusicKey, 100);
            SoundSettings.SetSound(100);
            SoundSettings.SetMusic(100);
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _audio = Object.FindAnyObjectByType<GameAudio>();
            Assert.IsNotNull(_audio, "the Audio object is in the scene");
            GameTimeSystem.Current.SetSpeed(1f);
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            ResetGame();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
            Restore(SoundSettings.SoundKey, _hadSound, _oldSound);
            Restore(SoundSettings.MusicKey, _hadMusic, _oldMusic);
            PlayerPrefs.Save();
            SoundSettings.Reload();
        }

        private static void ResetGame()
        {
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static void Restore(string key, bool had, int value)
        {
            if (had)
            {
                PlayerPrefs.SetInt(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static void Press(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);

        private static StatsPanel Stats => Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include);

        private long NextKey() => ++_attackKey;

        [Test]
        public void Audio_IsWired_EveryButtonClicks_TheMusicLoops()
        {
            Assert.AreSame(_audio, GameAudio.Current);
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                Assert.IsNotNull(_audio.ClipFor(cue), cue + " has a clip");
            }
            Assert.IsNotNull(_audio.MusicClip);
            Assert.AreEqual(AudioClipLoadType.Streaming, _audio.MusicClip.loadType, "the music streams from the file (little memory)");
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, _audio.RifleShotClip.loadType, "a shot plays without a delay");

            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsNotNull(button.GetComponent<ClickSound>(), button.name + " clicks");
            }

            AudioSource music = _audio.MusicSource;
            Assert.IsTrue(music.isPlaying, "the music plays");
            Assert.IsTrue(music.loop, "and starts again at the end");
            Assert.Greater(music.volume, 0f);
            Assert.AreEqual(0f, music.spatialBlend, "the same everywhere on the map");
        }

        [UnityTest]
        public IEnumerator PressingAButton_Clicks_NotWhenItCannotBePressed_NorAtSound0()
        {
            Button button = Stats.OpenButton;
            int clicks = _audio.Played(SoundCue.Click);
            Press(button);
            Assert.AreEqual(clicks + 1, _audio.Played(SoundCue.Click), "a click");
            Stats.Close();
            yield return null;

            button.interactable = false;
            Press(button);
            Assert.AreEqual(clicks + 1, _audio.Played(SoundCue.Click), "a button that cannot be pressed is silent");
            button.interactable = true;

            SoundSettings.SetSound(0);
            Press(button);
            Assert.AreEqual(clicks + 1, _audio.Played(SoundCue.Click), "nothing at Sound 0%");
            Stats.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RaidWarning_RingsTheBell_TheRaidStart_SoundsTheAlarm()
        {
            EventBus events = GameBootstrap.Instance.Events;
            var plan = new RaidPlan(1, 600, RaidSide.North, 2, 540);
            int bells = _audio.Played(SoundCue.RaidWarning), alarms = _audio.Played(SoundCue.RaidAlarm);
            events.Publish(new RaidWarningEvent(plan));
            Assert.AreEqual(bells + 1, _audio.Played(SoundCue.RaidWarning), "the bell");
            Assert.AreEqual(1, _audio.Playing(SoundCue.RaidWarning));
            events.Publish(new RaidStartedEvent(plan));
            Assert.AreEqual(alarms + 1, _audio.Played(SoundCue.RaidAlarm), "the alarm");
            events.Publish(new RaidStartedEvent(plan));
            Assert.AreEqual(alarms + 1, _audio.Played(SoundCue.RaidAlarm), "one alarm at a time");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AGuardsShot_IsARifle_AThiefsShot_APistol_NoneAtSound0()
        {
            GuardRecord first = Hire(), second = Hire();
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<ThiefSpawner>().TrySpawnAt(new Vector3(27f, 0f, 0f), out ThiefView thief));
            yield return null;
            yield return null; // the fighters are seen once before they shoot
            CombatResolver resolver = CombatSystem.Current.Resolver;

            int rifles = _audio.Played(SoundCue.RifleShot), pistols = _audio.Played(SoundCue.PistolShot);
            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(first.Id, thief.UnitId, 0.5f, NextKey(), out _));
            yield return null;
            Assert.AreEqual(rifles + 1, _audio.Played(SoundCue.RifleShot), "the guard's rifle");
            Assert.AreEqual(pistols, _audio.Played(SoundCue.PistolShot));

            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(thief.UnitId, first.Id, 0.5f, NextKey(), out _));
            yield return null;
            Assert.AreEqual(pistols + 1, _audio.Played(SoundCue.PistolShot), "the thief's pistol");

            SoundSettings.SetSound(0);
            rifles = _audio.Played(SoundCue.RifleShot);
            Assert.AreEqual(AttackResult.Success, resolver.TryAttack(second.Id, thief.UnitId, 0.5f, NextKey(), out _));
            yield return null;
            Assert.AreEqual(rifles, _audio.Played(SoundCue.RifleShot), "nothing at Sound 0%");
        }

        [UnityTest]
        public IEnumerator Pausing_StopsWorldSounds_NotClicksOrMusic()
        {
            Assert.IsTrue(_audio.Play(SoundCue.RaidAlarm));
            GameTimeSystem.Current.Pause();
            yield return null;
            Assert.IsTrue(_audio.IsPaused);
            Assert.AreEqual(1, _audio.Playing(SoundCue.RaidAlarm), "the alarm waits where it was");
            Assert.IsFalse(_audio.Play(SoundCue.RifleShot), "no new world sound while paused");
            Assert.IsTrue(_audio.Play(SoundCue.Click), "a button still clicks");
            Assert.IsTrue(_audio.MusicSource.isPlaying, "the music goes on");

            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            yield return null;
            Assert.IsFalse(_audio.IsPaused);
            Assert.IsTrue(_audio.Play(SoundCue.RifleShot));
            Assert.AreEqual(1f, _audio.MusicSource.pitch, "game speed does not change the pitch");
        }

        [UnityTest]
        public IEnumerator StatsWindow_SoundAndMusicButtons_Go100_50_0_Music0IsSilent()
        {
            StatsPanel stats = Stats;
            stats.Open();
            yield return null;
            Assert.IsNotNull(stats.SoundButton);
            Assert.IsNotNull(stats.MusicButton);
            Assert.AreEqual("Sound: 100%", stats.SoundText.text);
            Assert.AreEqual("Music: 100%", stats.MusicText.text);
            Assert.IsNotNull(stats.SoundButton.GetComponent<ClickSound>(), "the new buttons click too");
            float full = _audio.MusicSource.volume;

            stats.SoundButton.onClick.Invoke();
            Assert.AreEqual("Sound: 50%", stats.SoundText.text);
            Assert.AreEqual(50, SoundSettings.SoundLevel);
            stats.MusicButton.onClick.Invoke();
            Assert.AreEqual("Music: 50%", stats.MusicText.text);
            Assert.AreEqual(full * 0.5f, _audio.MusicSource.volume, 0.001f, "half the music");
            stats.MusicButton.onClick.Invoke();
            Assert.AreEqual("Music: 0%", stats.MusicText.text);
            Assert.AreEqual(0f, _audio.MusicSource.volume, "no music at 0%");
            stats.MusicButton.onClick.Invoke();
            Assert.AreEqual("Music: 100%", stats.MusicText.text);
            Assert.AreEqual(full, _audio.MusicSource.volume, 0.001f);

            SoundSettings.Reload();
            Assert.AreEqual(50, SoundSettings.SoundLevel, "kept on the phone");
            stats.Close();
            yield return null;
        }

        private static GuardRecord Hire()
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            return guard;
        }
    }
}
