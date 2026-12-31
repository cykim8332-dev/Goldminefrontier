using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The battle result window (STEP 106 — developer decision): when a raid is over it shows "Raid over" with the thieves (caught /
    /// got away) and the gold stolen, recovered and lost; OK closes it. (전투 결과 창)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidResultPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private Button _okButton;
        [Tooltip("STEP 123-B: colours of good (caught, recovered) and bad (got away, stolen, lost) numbers; the theme setup fills them.")]
        [SerializeField] private Color _goodColor = new Color(0.45f, 0.9f, 0.45f);
        [SerializeField] private Color _badColor = new Color(1f, 0.45f, 0.4f);

        private EventBus _events;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public TMP_Text BodyText => _bodyText;
        public Button OkButton => _okButton;

        private void Awake()
        {
            _okButton?.onClick.AddListener(Close);
            SetOpen(false);
        }

        private void Start()
        {
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<RaidEndedEvent>(OnRaidEnded);
        }

        private void OnDestroy()
        {
            _okButton?.onClick.RemoveListener(Close);
            _events?.Unsubscribe<RaidEndedEvent>(OnRaidEnded);
            _events = null;
        }

        private void OnRaidEnded(RaidEndedEvent e) => Show(e.Summary);

        /// <summary>Opens the window with this result (public for tests).</summary>
        public void Show(RaidSummary summary)
        {
            if (_titleText != null)
            {
                _titleText.text = Loc.T(RaidFormat.ResultTitle);
            }
            if (_bodyText != null)
            {
                _bodyText.text = RaidFormat.ResultBody(summary, "#" + ColorUtility.ToHtmlStringRGB(_goodColor),
                    "#" + ColorUtility.ToHtmlStringRGB(_badColor));
            }
            SetOpen(true);
        }

        /// <summary>The OK button.</summary>
        public void Close() => SetOpen(false);

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
        }
    }
}
