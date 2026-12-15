using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Development-only "Save" and "Load" buttons (STEP 107 — developer decision): Save writes every registered part of the game
    /// into one save text kept in memory; Load checks the whole text first and puts every part back only when all of it is good
    /// (nothing changes otherwise), then tells the scene (<see cref="GameStateRestoredEvent"/>) so miners, machines and guards
    /// appear again. Release builds never show them. Real save files on the phone come in STEP 108.
    /// (개발용 저장·불러오기 버튼: 메모리에 저장, 전부 검사 후 복원, 출시 빌드에는 없음)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DevSaveButtons : MonoBehaviour
    {
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;

        [Tooltip("Shows what happened (optional).")]
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("Show the buttons outside development builds too (tests only).")]
        [SerializeField] private bool _alwaysShow;

        private string _saved;

        public Button SaveButton => _saveButton;

        public Button LoadButton => _loadButton;

        public TMP_Text StatusText => _statusText;

        /// <summary>The save text kept in memory (null before the first save).</summary>
        public string SavedText => _saved;

        /// <summary>The last error (null when the last action worked).</summary>
        public string LastError { get; private set; }

        /// <summary>Notes of the last load (parts without saved data, saved parts nobody uses).</summary>
        public List<string> LastNotes { get; } = new List<string>();

        private bool Allowed => Debug.isDebugBuild || _alwaysShow;

        private void Awake()
        {
            bool show = Allowed;
            if (_saveButton != null)
            {
                _saveButton.gameObject.SetActive(show);
                _saveButton.onClick.AddListener(OnSaveButton);
            }
            if (_loadButton != null)
            {
                _loadButton.gameObject.SetActive(show);
                _loadButton.onClick.AddListener(OnLoadButton);
            }
            if (_statusText != null)
            {
                _statusText.gameObject.SetActive(show);
                _statusText.text = "";
            }
        }

        private void OnDestroy()
        {
            _saveButton?.onClick.RemoveListener(OnSaveButton);
            _loadButton?.onClick.RemoveListener(OnLoadButton);
        }

        private void Update()
        {
            if (_loadButton != null && _loadButton.gameObject.activeSelf)
            {
                _loadButton.interactable = _saved != null;
            }
        }

        private void OnSaveButton() => SaveNow();

        private void OnLoadButton() => LoadNow();

        /// <summary>Saves the whole game into memory. False (with <see cref="LastError"/>) when it could not.</summary>
        public bool SaveNow()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (!Allowed || bootstrap == null)
            {
                return Fail("The game is not running.");
            }
            string text = SaveGameSerializer.TrySerialize(bootstrap.Saves.All, out string error);
            if (text == null)
            {
                return Fail(error);
            }
            _saved = text;
            LastError = null;
            GameLog.Info("Save", "Development save: " + bootstrap.Saves.Count + " parts, " + text.Length + " characters.", this);
            Show("Saved " + TimeNow());
            return true;
        }

        /// <summary>Loads the save kept in memory (all or nothing). False (with <see cref="LastError"/>) when nothing was changed.</summary>
        public bool LoadNow() => LoadText(_saved);

        /// <summary>Loads this save text (all or nothing; public for tests). False when nothing was changed.</summary>
        public bool LoadText(string text)
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            LastNotes.Clear();
            if (!Allowed || bootstrap == null)
            {
                return Fail("The game is not running.");
            }
            if (string.IsNullOrEmpty(text))
            {
                return Fail("Nothing saved yet.");
            }
            if (!SaveGameSerializer.TryParse(text, out SaveFileData file, out string error)
                || !SaveGameSerializer.TryRestore(file, bootstrap.Saves.All, out error, LastNotes))
            {
                return Fail(error);
            }
            LastError = null;
            bootstrap.Events.Publish(new GameStateRestoredEvent());
            foreach (string note in LastNotes)
            {
                GameLog.Info("Save", note, this);
            }
            GameLog.Info("Save", "Development load done.", this);
            Show("Loaded " + TimeNow());
            return true;
        }

        private bool Fail(string error)
        {
            LastError = string.IsNullOrEmpty(error) ? "Unknown error." : error;
            GameLog.Warning("Save", "Development save/load failed: " + LastError, this);
            Show("Failed: " + LastError);
            return false;
        }

        private void Show(string text)
        {
            if (_statusText != null)
            {
                _statusText.text = text;
            }
        }

        private static string TimeNow()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            return time != null && time.Clock != null ? "day " + time.Clock.Day + " " + time.Clock.Hour.ToString("00") + ":" + time.Clock.Minute.ToString("00") : "";
        }
    }
}
