using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Development-only "Save" and "Load" buttons (STEP 107; STEP 108 — developer decision: they use the save file on the device).
    /// Save writes the whole game to the save file through the <see cref="SaveSystem"/> (safe replace, the one before kept as backup);
    /// Load reads the save file — or the backup when it is missing or broken — checks every part and puts them all back (nothing
    /// changes otherwise). The line above shows what happened. Release builds never show them; loading on start is STEP 109.
    /// (개발용 저장·불러오기 버튼: 폰의 저장 파일 사용, 망가지면 백업에서, 출시 빌드에는 없음)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DevSaveButtons : MonoBehaviour
    {
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;

        [Tooltip("STEP 109: starts a new game (tap twice).")]
        [SerializeField] private Button _newGameButton;

        /// <summary>Real seconds the New game button waits for the second tap.</summary>
        public const float ConfirmSeconds = 4f;

        private float _confirmUntil = -1f;
        private string _newGameLabel;

        [Tooltip("Shows what happened (optional).")]
        [SerializeField] private TMP_Text _statusText;

        [Tooltip("Show the buttons outside development builds too (tests only).")]
        [SerializeField] private bool _alwaysShow;

        public Button SaveButton => _saveButton;

        public Button LoadButton => _loadButton;

        public Button NewGameButton => _newGameButton;

        /// <summary>True while the New game button waits for the second tap.</summary>
        public bool AskingNewGame => _confirmUntil >= 0f && Time.unscaledTime <= _confirmUntil;

        public TMP_Text StatusText => _statusText;

        /// <summary>The last error (null when the last action worked).</summary>
        public string LastError { get; private set; }

        /// <summary>Where the last load came from.</summary>
        public SaveReadSource LastSource { get; private set; }

        /// <summary>Notes of the last load (parts without saved data, saved parts nobody uses).</summary>
        public List<string> LastNotes { get; } = new List<string>();

        private bool Allowed => Debug.isDebugBuild || _alwaysShow;

        private static SaveSystem Saver => SaveSystem.Current;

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
            if (_newGameButton != null)
            {
                _newGameButton.gameObject.SetActive(show);
                _newGameButton.onClick.AddListener(OnNewGameButton);
                TMP_Text label = _newGameButton.GetComponentInChildren<TMP_Text>(true);
                _newGameLabel = label != null ? label.text : "New game";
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
            _newGameButton?.onClick.RemoveListener(OnNewGameButton);
        }

        private float _checkTimer;

        private void Update()
        {
            // looking for the files is slow-ish: twice a second is enough
            _checkTimer -= Time.unscaledDeltaTime;
            if (_confirmUntil >= 0f && !AskingNewGame)
            {
                _confirmUntil = -1f;
                SetNewGameLabel(_newGameLabel);
                Show("");
            }
            if (_loadButton != null && _loadButton.gameObject.activeSelf && _checkTimer <= 0f)
            {
                _checkTimer = 0.5f;
                _loadButton.interactable = Saver != null && Saver.Store != null && Saver.Store.HasSave;
            }
        }

        private void OnSaveButton() => SaveNow();

        private void OnLoadButton() => LoadNow();

        private void OnNewGameButton() => NewGamePressed();

        /// <summary>
        /// The New game button (public for tests): the first tap asks "Start a new game?" (the button says "Sure?"), a second tap within
        /// <see cref="ConfirmSeconds"/> starts it. True when the new game started.
        /// </summary>
        public bool NewGamePressed()
        {
            if (!Allowed || Saver == null)
            {
                return Fail("The game is not running.");
            }
            if (!AskingNewGame)
            {
                _confirmUntil = Time.unscaledTime + ConfirmSeconds;
                SetNewGameLabel("Sure?");
                Show("Start a new game? Tap again");
                return false;
            }
            _confirmUntil = -1f;
            SetNewGameLabel(_newGameLabel);
            if (!Saver.StartNewGame())
            {
                return Fail("Could not start a new game.");
            }
            LastError = null;
            _checkTimer = 0f;
            Show("New game " + TimeNow());
            return true;
        }

        private void SetNewGameLabel(string text)
        {
            TMP_Text label = _newGameButton != null ? _newGameButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null && text != null)
            {
                label.text = text;
            }
        }

        /// <summary>Saves the whole game to the save file. False (with <see cref="LastError"/>) when it could not.</summary>
        public bool SaveNow()
        {
            if (!Allowed || Saver == null)
            {
                return Fail("The game is not running.");
            }
            SaveWriteResult result = Saver.SaveNow("dev");
            if (result != SaveWriteResult.Success)
            {
                return Fail(Saver.LastError ?? result.ToString());
            }
            LastError = null;
            _checkTimer = 0f;
            Show("Saved " + TimeNow());
            return true;
        }

        /// <summary>Loads the save file (or its backup), all or nothing. False (with <see cref="LastError"/>) when nothing was changed.</summary>
        public bool LoadNow()
        {
            LastNotes.Clear();
            LastSource = SaveReadSource.None;
            if (!Allowed || Saver == null)
            {
                return Fail("The game is not running.");
            }
            if (!Saver.TryLoadFile(out SaveReadSource source, out string error, LastNotes))
            {
                return Fail(error);
            }
            LastSource = source;
            return Loaded(source == SaveReadSource.Backup ? " from backup" : "");
        }

        /// <summary>Loads this save text (all or nothing; public for tests). False when nothing was changed.</summary>
        public bool LoadText(string text)
        {
            LastNotes.Clear();
            if (!Allowed || Saver == null)
            {
                return Fail("The game is not running.");
            }
            if (string.IsNullOrEmpty(text))
            {
                return Fail("Nothing saved yet.");
            }
            if (!Saver.TryLoadText(text, out string error, LastNotes))
            {
                return Fail(error);
            }
            return Loaded("");
        }

        private bool Loaded(string from)
        {
            LastError = null;
            foreach (string note in LastNotes)
            {
                GameLog.Info("Save", note, this);
            }
            GameLog.Info("Save", "Development load done" + from + ".", this);
            Show("Loaded " + TimeNow() + from);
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
