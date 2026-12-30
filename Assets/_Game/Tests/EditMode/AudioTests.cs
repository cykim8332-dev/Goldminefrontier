using System.IO;
using System.Linq;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 125-A sound rules: the Sound and Music buttons go 100% → 50% → 0% → 100% with their words, the choice is kept on the phone
    /// (starting at 100%), copies at once are limited (4 shots), world sounds stop while paused but clicks do not, and every sound file in
    /// Assets/_Game/Audio has its source and licence written in DEPENDENCIES.md. (소리 규칙 테스트: 음량 순서·기억·동시 개수·사용 조건 기록)
    /// </summary>
    public class AudioTests
    {
        [Test]
        public void VolumeButtons_Go100_50_0_AndBack_WithTheirWords()
        {
            Assert.AreEqual(50, AudioRules.Next(100));
            Assert.AreEqual(0, AudioRules.Next(50));
            Assert.AreEqual(100, AudioRules.Next(0));
            Assert.AreEqual(100, AudioRules.FromStored(37), "an unknown stored value is 100%");
            Assert.AreEqual("Sound: 100%", AudioRules.SoundLabel(100));
            Assert.AreEqual("Sound: 0%", AudioRules.SoundLabel(0));
            Assert.AreEqual("Music: 50%", AudioRules.MusicLabel(50));
            Assert.AreEqual(1f, AudioRules.Volume(100));
            Assert.AreEqual(0.5f, AudioRules.Volume(50));
            Assert.AreEqual(0f, AudioRules.Volume(0));
            CollectionAssert.AreEqual(new[] { 100, 50, 0 }, AudioRules.Levels);
        }

        [Test]
        public void Levels_AreRememberedOnThePhone_AndStartAt100()
        {
            bool hadSound = PlayerPrefs.HasKey(SoundSettings.SoundKey), hadMusic = PlayerPrefs.HasKey(SoundSettings.MusicKey);
            int oldSound = PlayerPrefs.GetInt(SoundSettings.SoundKey, 100), oldMusic = PlayerPrefs.GetInt(SoundSettings.MusicKey, 100);
            try
            {
                PlayerPrefs.DeleteKey(SoundSettings.SoundKey);
                PlayerPrefs.DeleteKey(SoundSettings.MusicKey);
                SoundSettings.Reload();
                Assert.AreEqual(100, SoundSettings.SoundLevel, "starts at 100%");
                Assert.AreEqual(100, SoundSettings.MusicLevel, "starts at 100%");

                int changes = 0;
                System.Action count = () => changes++;
                SoundSettings.Changed += count;
                SoundSettings.SetSound(50);
                SoundSettings.SetMusic(0);
                SoundSettings.SetMusic(0);
                SoundSettings.Changed -= count;
                Assert.AreEqual(2, changes, "a change is told once, the same value again is not a change");

                SoundSettings.Reload();
                Assert.AreEqual(50, SoundSettings.SoundLevel, "remembered");
                Assert.AreEqual(0, SoundSettings.MusicLevel, "remembered");
                SoundSettings.SetSound(33);
                Assert.AreEqual(100, SoundSettings.SoundLevel, "only 100, 50 or 0");
            }
            finally
            {
                Restore(SoundSettings.SoundKey, hadSound, oldSound);
                Restore(SoundSettings.MusicKey, hadMusic, oldMusic);
                PlayerPrefs.Save();
                SoundSettings.Reload();
            }
        }

        [Test]
        public void CopiesAtOnce_AreLimited()
        {
            Assert.AreEqual(4, AudioRules.MaxAtOnce(SoundCue.RifleShot));
            Assert.AreEqual(4, AudioRules.MaxAtOnce(SoundCue.PistolShot));
            Assert.AreEqual(1, AudioRules.MaxAtOnce(SoundCue.RaidAlarm));
            Assert.AreEqual(1, AudioRules.MaxAtOnce(SoundCue.RaidWarning));
            Assert.IsTrue(AudioRules.CanStart(SoundCue.RifleShot, 3));
            Assert.IsFalse(AudioRules.CanStart(SoundCue.RifleShot, 4), "a fifth shot waits");
            Assert.IsFalse(AudioRules.CanStart(SoundCue.RaidAlarm, 1), "one alarm at a time");
            Assert.LessOrEqual(AudioRules.MaxAtOnce(SoundCue.RifleShot) + AudioRules.MaxAtOnce(SoundCue.PistolShot)
                + AudioRules.MaxAtOnce(SoundCue.RaidAlarm) + AudioRules.MaxAtOnce(SoundCue.RaidWarning), GameAudio.Voices,
                "enough sources for every world sound at its limit");
        }

        [Test]
        public void WorldSounds_StopWhilePaused_ButtonClicksDoNot()
        {
            Assert.IsFalse(AudioRules.StopsWhilePaused(SoundCue.Click));
            Assert.IsTrue(AudioRules.StopsWhilePaused(SoundCue.RifleShot));
            Assert.IsTrue(AudioRules.StopsWhilePaused(SoundCue.PistolShot));
            Assert.IsTrue(AudioRules.StopsWhilePaused(SoundCue.RaidAlarm));
            Assert.IsTrue(AudioRules.StopsWhilePaused(SoundCue.RaidWarning));
        }

        [Test]
        public void EverySoundFile_HasItsSourceAndLicence_InDependencies()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string dependencies = File.ReadAllText(Path.Combine(root, "DEPENDENCIES.md"));
            string[] files = Directory.GetFiles(Path.Combine(Application.dataPath, "_Game/Audio"), "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".ogg") || f.EndsWith(".wav") || f.EndsWith(".mp3"))
                .Select(Path.GetFileName)
                .ToArray();
            Assert.GreaterOrEqual(files.Length, 6, "the six STEP 125-A sounds");
            foreach (string file in files)
            {
                string line = dependencies.Split('\n').FirstOrDefault(l => l.Contains(file));
                Assert.IsNotNull(line, file + " is written in DEPENDENCIES.md");
                StringAssert.Contains("CC0", line, file + " has its licence on its line");
                StringAssert.Contains("http", line, file + " has its source on its line");
            }
        }

        [Test]
        public void WorkSounds_AreFullUpClose_FadeWithDistance_AndAreSilentFarAway()
        {
            Assert.AreEqual(1f, AudioRules.DistanceVolume(0f));
            Assert.AreEqual(1f, AudioRules.DistanceVolume(AudioRules.NearMeters));
            float halfway = (AudioRules.NearMeters + AudioRules.FarMeters) / 2f;
            Assert.AreEqual(0.5f, AudioRules.DistanceVolume(halfway), 0.001f);
            Assert.AreEqual(0f, AudioRules.DistanceVolume(AudioRules.FarMeters));
            Assert.AreEqual(0f, AudioRules.DistanceVolume(500f));
            Assert.Greater(AudioRules.DistanceVolume(20f), AudioRules.DistanceVolume(40f), "nearer is louder");
        }

        [Test]
        public void WorkSounds_SitLeftOrRight_WhereTheThingIsOnScreen()
        {
            Assert.AreEqual(0f, AudioRules.Pan(0.5f), "the middle: both ears");
            Assert.AreEqual(-AudioRules.MaxPan, AudioRules.Pan(0f), 0.001f, "left edge");
            Assert.AreEqual(AudioRules.MaxPan, AudioRules.Pan(1f), 0.001f, "right edge");
            Assert.AreEqual(AudioRules.MaxPan, AudioRules.Pan(3f), "off screen stays at the most");
            Assert.Less(AudioRules.MaxPan, 1f, "never only one ear");
        }

        [Test]
        public void OnlyTheNearestWorkSounds_Play_AtMostSix()
        {
            var meters = new[] { 50f, 5f, 70f, 10f, 30f, 20f, 40f, 25f, 12f };
            int[] chosen = AudioRules.Nearest(meters, AudioRules.MaxLoops);
            Assert.AreEqual(6, AudioRules.MaxLoops);
            CollectionAssert.AreEqual(new[] { 1, 3, 8, 5, 7, 4 }, chosen, "nearest first, six of them");
            CollectionAssert.AreEqual(new[] { 1, 3 }, AudioRules.Nearest(new[] { 61f, 5f, 99f, 10f }, 6), "too far away is never heard");
            Assert.IsEmpty(AudioRules.Nearest(new float[0], 6));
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
    }
}
