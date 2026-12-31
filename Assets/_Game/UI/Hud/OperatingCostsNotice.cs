using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Midnight operating cost notice (STEP 087, developer decision): shows "Daily costs: -$135 (equipment $70, buildings $45,
    /// power $20)" for a few seconds below the payday notice, in red with the amount still owed when money ran short. Real seconds, so
    /// it stays readable at 3x speed or paused. (운영비 알림: 자정에 몇 초 동안, 밀린 비용이 있으면 빨간 글씨)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OperatingCostsNotice : MonoBehaviour
    {
        private static readonly Color PaidColor = new Color(0.95f, 0.85f, 0.5f, 1f);
        private static readonly Color OwedColor = new Color(0.94f, 0.42f, 0.35f, 1f);

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _text;

        [Tooltip("Real seconds the notice stays on screen.")]
        [SerializeField, Min(0.5f)] private float _seconds = 5f;

        private EventBus _events;
        private float _hideAt = -1f;

        public bool IsShowing => _root != null && _root.activeSelf;
        public TMP_Text Text => _text;

        private void Start()
        {
            Hide();
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<OperatingCostsPaidEvent>(OnPaid);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<OperatingCostsPaidEvent>(OnPaid);
            _events = null;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
        }

        /// <summary>Shows the notice for a midnight bill (public for tests).</summary>
        public void Show(OperatingCostsPaidEvent e)
        {
            string message = OperatingCostsFormat.Notice(e);
            if (message == null)
            {
                return;
            }
            if (_text != null)
            {
                _text.text = Loc.T(message); // STEP 126-B: fixed notices; translated sentences pass through
                _text.color = e.Owed > 0 ? OwedColor : PaidColor;
            }
            if (_root != null)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
            }
            _hideAt = Time.unscaledTime + _seconds;
        }

        public void Hide()
        {
            _hideAt = -1f;
            if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
            }
        }

        private void OnPaid(OperatingCostsPaidEvent e) => Show(e);
    }
}
