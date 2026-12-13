using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The notice after building (STEP 094, developer decision): "Built Basic Gold Plant (-$4,000)" for a few real seconds when a
    /// <see cref="BuildingBuiltEvent"/> comes. (건설 완료 알림: 몇 초 동안)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildNotice : MonoBehaviour
    {
        private static readonly Color NoticeColor = new Color(0.45f, 1f, 0.5f, 1f);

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
            _events?.Subscribe<BuildingBuiltEvent>(Show);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<BuildingBuiltEvent>(Show);
            _events = null;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
        }

        /// <summary>Shows the notice for a built building (public for tests).</summary>
        public void Show(BuildingBuiltEvent e)
        {
            if (_text != null)
            {
                _text.text = BuildFormat.BuiltText(e);
                _text.color = NoticeColor;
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
    }
}
