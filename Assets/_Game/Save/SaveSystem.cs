using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// Saves the game to the device (STEP 108 — developer decisions: every 2 real minutes and when the app goes to the background or
    /// closes; one backup; a failed save shows a red notice and the game goes on). Saving goes through <see cref="SaveFileStore"/>
    /// so a save that breaks halfway never harms the last good file. Loading (the development Load button now; on start in STEP 109)
    /// reads the save file or its backup, checks every part and puts them all back, then tells the scene
    /// (<see cref="GameStateRestoredEvent"/>). Put it on a child of the GameBootstrap.
    /// (자동 저장·앱 내릴 때 저장·실패 알림, 파일에서 불러오기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Save";

        [Tooltip("Real seconds between two automatic saves.")]
        [SerializeField, Min(10f)] private float _autoSaveSeconds = 120f;

        [Tooltip("Save automatically (off only for tests).")]
        [SerializeField] private bool _autoSave = true;

        private bool _saving;

        public static SaveSystem Current { get; private set; }

        public string SystemName => "Save";

        public int InitOrder => SystemInitOrder.Services + 20;

        public SaveFileStore Store { get; private set; }

        /// <summary>Real seconds between two automatic saves (at least 1; tests make it short).</summary>
        public float AutoSaveSeconds
        {
            get => _autoSaveSeconds;
            set => _autoSaveSeconds = value < 1f ? 1f : value;
        }

        /// <summary>Real seconds since the last save try.</summary>
        public float SinceLastSave { get; private set; }

        public bool AutoSave
        {
            get => _autoSave;
            set => _autoSave = value;
        }

        /// <summary>Saves that worked since the start (for tests).</summary>
        public int Saves { get; private set; }

        public SaveWriteResult LastResult { get; private set; }

        public string LastError { get; private set; }

        public void Initialize()
        {
            Current = this;
            if (Store == null)
            {
                Store = new SaveFileStore(Application.persistentDataPath);
            }
            SinceLastSave = 0f;
            GameLog.Info(LogCategory, "Save file: " + Store.MainPath + " (every " + _autoSaveSeconds + " s and when the app goes away).", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Saves to another place from now on (tests use a temporary folder).</summary>
        public void UseStore(SaveFileStore store)
        {
            Store = store ?? new SaveFileStore(Application.persistentDataPath);
        }

        private void Update()
        {
            SinceLastSave += Time.unscaledDeltaTime;
            if (_autoSave && SinceLastSave >= _autoSaveSeconds)
            {
                SaveNow("auto");
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _autoSave)
            {
                SaveNow("pause");
            }
        }

        private void OnApplicationQuit()
        {
            if (_autoSave)
            {
                SaveNow("quit");
            }
        }

        /// <summary>Saves the whole game to the save file now. Anything but Success keeps the last good save and shows the failure.</summary>
        public SaveWriteResult SaveNow(string reason)
        {
            if (_saving)
            {
                return SaveWriteResult.Busy;
            }
            _saving = true;
            try
            {
                SinceLastSave = 0f;
                GameBootstrap bootstrap = GameBootstrap.Instance;
                string error = null;
                SaveWriteResult result;
                string text = bootstrap != null ? SaveGameSerializer.TrySerialize(bootstrap.Saves.All, out error) : null;
                if (bootstrap == null)
                {
                    error = "The game is not running.";
                    result = SaveWriteResult.NoData;
                }
                else if (text == null)
                {
                    result = SaveWriteResult.NoData;
                }
                else
                {
                    result = Store.TryWrite(text, out error);
                }
                LastResult = result;
                LastError = error;
                if (result == SaveWriteResult.Success)
                {
                    Saves++;
                    GameLog.Info(LogCategory, "Saved (" + reason + "): " + text.Length + " characters.", this);
                    bootstrap.Events.Publish(new GameSavedEvent(reason, text.Length));
                }
                else
                {
                    GameLog.Warning(LogCategory, "Save failed (" + reason + ", " + result + "): " + error + " The previous save is kept.", this);
                    bootstrap?.Events.Publish(new SaveFailedEvent(reason, result, error));
                }
                return result;
            }
            finally
            {
                _saving = false;
            }
        }

        /// <summary>
        /// Loads the save file (or its backup when the save file is missing, broken or does not fit): every part is checked first and
        /// nothing changes unless all of it is good. False with the reason when nothing was loaded.
        /// </summary>
        public bool TryLoadFile(out SaveReadSource source, out string error, List<string> notes = null)
        {
            source = SaveReadSource.None;
            string mainError = null;
            if (Store.TryRead(SaveReadSource.Main, out string text, out SaveFileData file, out error))
            {
                if (TryApply(file, out error, notes))
                {
                    source = SaveReadSource.Main;
                    return true;
                }
            }
            mainError = error;
            if (Store.TryRead(SaveReadSource.Backup, out text, out file, out error) && TryApply(file, out error, notes))
            {
                source = SaveReadSource.Backup;
                GameLog.Warning(LogCategory, "The save file could not be used (" + mainError + "); loaded the backup.", this);
                return true;
            }
            error = mainError + " " + error;
            return false;
        }

        /// <summary>Loads a save text (all or nothing). False with the reason when nothing changed.</summary>
        public bool TryLoadText(string text, out string error, List<string> notes = null)
        {
            if (!SaveGameSerializer.TryParse(text, out SaveFileData file, out error))
            {
                return false;
            }
            return TryApply(file, out error, notes);
        }

        private bool TryApply(SaveFileData file, out string error, List<string> notes)
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null)
            {
                error = "The game is not running.";
                return false;
            }
            if (!SaveGameSerializer.TryRestore(file, bootstrap.Saves.All, out error, notes))
            {
                return false;
            }
            SinceLastSave = 0f;
            bootstrap.Events.Publish(new GameStateRestoredEvent());
            return true;
        }
    }
}
