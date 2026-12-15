using System.Collections;
using System.Collections.Generic;
using System.IO;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Save;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 108 in the test mine (a temporary save folder, never the player's): the game saves itself on the timer and when the app
    /// goes to the background; a failed save shows the red notice and the game goes on; the Load button reads the backup when the
    /// save file is broken. (자동 저장·앱 내릴 때 저장·실패 알림·백업에서 불러오기)
    /// </summary>
    public class SaveSystemSceneTests
    {
        private SaveSystem _saver;
        private DevSaveButtons _buttons;
        private string _folder;
        private readonly List<GameSavedEvent> _saved = new List<GameSavedEvent>();
        private readonly List<SaveFailedEvent> _failed = new List<SaveFailedEvent>();
        private float _seconds;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            EconomySystem.Current.Wallet.ResetToNewGame();
            _saver = SaveSystem.Current;
            Assert.IsNotNull(_saver, "the save system is in the scene");
            _buttons = Object.FindAnyObjectByType<DevSaveButtons>();
            _folder = Path.Combine(Path.GetTempPath(), "gmf_saver_test_" + System.Guid.NewGuid().ToString("N"));
            _saver.UseStore(new SaveFileStore(_folder));
            _seconds = _saver.AutoSaveSeconds;
            _saved.Clear();
            _failed.Clear();
            GameBootstrap.Instance.Events.Subscribe<GameSavedEvent>(OnSaved);
            GameBootstrap.Instance.Events.Subscribe<SaveFailedEvent>(OnFailed);
        }

        [TearDown]
        public void TearDown()
        {
            GameBootstrap.Instance?.Events.Unsubscribe<GameSavedEvent>(OnSaved);
            GameBootstrap.Instance?.Events.Unsubscribe<SaveFailedEvent>(OnFailed);
            if (SaveSystem.Current != null)
            {
                SaveSystem.Current.AutoSaveSeconds = _seconds;
                SaveSystem.Current.AutoSave = false; // test mode (STEP 109)
                SaveSystem.Current.UseStore(null);
            }
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
            if (_folder != null && File.Exists(_folder))
            {
                File.Delete(_folder);
            }
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private void OnSaved(GameSavedEvent e) => _saved.Add(e);

        private void OnFailed(SaveFailedEvent e) => _failed.Add(e);

        [UnityTest]
        public IEnumerator Defaults_SaveEveryTwoMinutes_ToTheAppFolder()
        {
            Assert.AreEqual(120f, _seconds, "developer decision: every 2 real minutes");
            Assert.IsTrue(SaveSystem.UnderTest);
            Assert.IsFalse(_saver.AutoSave, "tests never save on their own");
            _saver.UseStore(null);
            Assert.AreNotEqual(Path.Combine(Application.persistentDataPath, SaveFileStore.FileName), _saver.Store.MainPath,
                "tests never use the player's save folder");
            Assert.AreNotEqual(StartLoadResult.NotYet, _saver.StartLoad, "the start load ran (and was skipped in test mode)");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AutoSave_OnTheTimer_WritesTheSaveFile()
        {
            _saver.AutoSaveSeconds = 1f;
            _saver.AutoSave = true;
            Assert.IsFalse(File.Exists(_saver.Store.MainPath));
            for (float t = 0f; t < 5f && _saved.Count == 0; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(1, _saved.Count, "saved once after a second");
            Assert.AreEqual("auto", _saved[0].Reason);
            Assert.IsTrue(File.Exists(_saver.Store.MainPath));
            Assert.Less(_saver.SinceLastSave, 1f, "the timer starts again");
        }

        [UnityTest]
        public IEnumerator AppGoesToTheBackground_Saves()
        {
            _saver.AutoSave = true;
            _saver.SendMessage("OnApplicationPause", true);
            Assert.AreEqual(1, _saved.Count);
            Assert.AreEqual("pause", _saved[0].Reason);
            _saver.SendMessage("OnApplicationPause", false);
            Assert.AreEqual(1, _saved.Count, "coming back does not save");
            Assert.IsTrue(File.Exists(_saver.Store.MainPath));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FailedSave_ShowsTheRedNotice_KeepsTheSave_AndTheGameGoesOn()
        {
            _saver.AutoSave = false;
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            string good = File.ReadAllText(_saver.Store.MainPath);
            // a folder that cannot be used: the save folder path is a file
            string blocked = _folder + "_file";
            File.WriteAllText(blocked, "x");
            try
            {
                var broken = new SaveFileStore(Path.Combine(blocked, "inner"));
                _saver.UseStore(broken);
                Assert.AreEqual(SaveWriteResult.WriteFailed, _saver.SaveNow("test"));
            }
            finally
            {
                File.Delete(blocked);
            }
            Assert.AreEqual(1, _failed.Count);
            Assert.AreEqual(SaveWriteResult.WriteFailed, _failed[0].Result);
            Assert.IsNotNull(_saver.LastError);
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual(BuildNotice.SaveFailedText, notice.Text.text);
            Assert.AreEqual(BuildNotice.AlarmColor, notice.Text.color);
            Assert.AreEqual(good, File.ReadAllText(Path.Combine(_folder, SaveFileStore.FileName)), "the good save is untouched");
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            for (float t = 0f; t < 3f && GameTimeSystem.Current.Clock.TotalMinutes == minute; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            GameTimeSystem.Current.SetSpeed(1f);
            Assert.Greater(GameTimeSystem.Current.Clock.TotalMinutes, minute, "the game goes on");
            GameTimeSystem.Current.Clock.SetTime(minute);
        }

        [UnityTest]
        public IEnumerator Load_BrokenSaveFile_UsesTheBackup()
        {
            _saver.AutoSave = false;
            long start = EconomySystem.Current.Wallet.Balance;
            Assert.IsTrue(_buttons.SaveNow(), _buttons.LastError);
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(1000, "test", out _));
            Assert.IsTrue(_buttons.SaveNow(), _buttons.LastError);
            File.WriteAllText(_saver.Store.MainPath, "{ broken");
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(500, "test", out _));

            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            Assert.AreEqual(SaveReadSource.Backup, _buttons.LastSource);
            Assert.AreEqual(start, EconomySystem.Current.Wallet.Balance, "the backup (the first save) came back");
            StringAssert.EndsWith("from backup", _buttons.StatusText.text);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("loaded the backup"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Load_NoSave_ChangesNothing()
        {
            long money = EconomySystem.Current.Wallet.Balance;
            Assert.IsFalse(_buttons.LoadNow());
            StringAssert.StartsWith("Failed", _buttons.StatusText.text);
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance);
            yield return null;
        }
    }
}
