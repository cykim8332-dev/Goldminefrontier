using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Data;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The build menu (STEP 092, developer decision: a "Build" button next to the others opens one card per building; choosing one
    /// closes the menu and starts the building preview). Game time keeps running. Nothing is bought here (the preview's Build button builds, STEP 094).
    /// (건설 메뉴: Build 버튼 → 건물 카드 목록 → 고르면 미리보기 시작)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildMenuPanel : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private BuildPreviewController _preview;

        [Tooltip("Hidden while the menu is open, besides the Build button (shown again as they were when it closes).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];

        [Header("Cards (one per building card, in the construction system's order)")]
        [SerializeField] private BuildingCardView[] _cards = new BuildingCardView[0];

        private readonly List<UnityEngine.Events.UnityAction> _cardHandlers = new List<UnityEngine.Events.UnityAction>();
        private readonly HiddenWhileOpen _hidden = new HiddenWhileOpen();

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public Button OpenButton => _openButton;
        public Button CloseButton => _closeButton;
        public IReadOnlyList<BuildingCardView> Cards => _cards;

        private void Awake()
        {
            if (_openButton != null)
            {
                _openButton.onClick.AddListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction handler = () => Choose(index);
                _cardHandlers.Add(handler);
                if (_cards[i] != null && _cards[i].ChooseButton != null)
                {
                    _cards[i].ChooseButton.onClick.AddListener(handler);
                }
            }
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_openButton != null)
            {
                _openButton.onClick.RemoveListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
            for (int i = 0; i < _cards.Length && i < _cardHandlers.Count; i++)
            {
                if (_cards[i] != null && _cards[i].ChooseButton != null)
                {
                    _cards[i].ChooseButton.onClick.RemoveListener(_cardHandlers[i]);
                }
            }
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }
            IReadOnlyList<BuildingDefinition> cards = ConstructionSystem.Current != null
                ? ConstructionSystem.Current.CardList : (IReadOnlyList<BuildingDefinition>)new BuildingDefinition[0];
            for (int i = 0; i < _cards.Length; i++)
            {
                BuildingCardView view = _cards[i];
                if (view == null)
                {
                    continue;
                }
                bool has = i < cards.Count;
                view.gameObject.SetActive(has);
                if (has)
                {
                    view.Show(cards[i]);
                }
            }
            _panel.SetActive(true);
            _hidden.Hide(_openButton != null ? _openButton.gameObject : null, _hideWhileOpen);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            _panel.SetActive(false);
            _hidden.Restore();
        }

        /// <summary>Closes the menu and starts the preview of a card (public for tests).</summary>
        public void Choose(int index)
        {
            BuildingCardView view = index >= 0 && index < _cards.Length ? _cards[index] : null;
            if (view == null || view.Card == null)
            {
                return;
            }
            Close();
            if (_preview != null)
            {
                _preview.Begin(view.Card);
            }
        }
    }
}
