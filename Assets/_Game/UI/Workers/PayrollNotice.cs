using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Payday notice (STEP 060, developer decision): at game midnight shows "Paid wages $280" for a few seconds, or in red how
    /// many workers could not be paid. Nothing when nobody is hired. Real seconds, so it stays readable at 3x speed or paused.
    /// (급여 지급 알림: 자정에 몇 초 동안 표시, 모자라면 빨간 글씨)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PayrollNotice : MonoBehaviour
    {
        private static readonly Color PaidColor = new Color(0.55f, 0.92f, 0.55f, 1f);
        private static readonly Color UnpaidColor = new Color(0.94f, 0.42f, 0.35f, 1f);

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _text;

        [Tooltip("Real seconds the notice stays on screen.")]
        [SerializeField, Min(0.5f)] private float _seconds = 4f;

        private EventBus _events;
        private float _hideAt = -1f;

        public bool IsShowing => _root != null && _root.activeSelf;
        public TMP_Text Text => _text;

        private void Start()
        {
            Hide();
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<PayrollPaidEvent>(OnPaid);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<PayrollPaidEvent>(OnPaid);
            _events = null;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
        }

        /// <summary>Shows the notice for a payday (public for tests).</summary>
        public void Show(PayrollPaidEvent e)
        {
            string message = CrewFormat.PaidNotice(e);
            if (message == null)
            {
                return;
            }
            if (_text != null)
            {
                _text.text = Loc.T(message); // STEP 126-B: fixed notices; translated sentences pass through
                _text.color = e.UnpaidWorkers > 0 ? UnpaidColor : PaidColor;
            }
            if (_root != null)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling(); // above the open screens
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

        private void OnPaid(PayrollPaidEvent e) => Show(e);
    }
}
