using System.Collections.Generic;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Equipment shop (STEP 070, developer decisions: a "Shop" button next to Hire and Crew opens a window with one card per equipment
    /// model; game time keeps running). The buy button only calls <see cref="EquipmentPurchase.TryBuy"/>; buttons are greyed with the
    /// reason from <see cref="EquipmentPurchase.CheckBuy"/>; cards update when the money or the fleet changes.
    /// (장비 구매 화면: Shop 버튼으로 열기, 모델마다 카드, 구매는 TryBuy만 호출, 살 수 없으면 회색과 이유)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopPanel : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Tooltip("Hidden while the shop is open, besides the Shop button (the Hire and Crew buttons).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];
        private readonly System.Collections.Generic.List<GameObject> _hiddenByMe = new System.Collections.Generic.List<GameObject>();

        [SerializeField] private TMP_Text _messageText;

        [Header("Cards (one per equipment model, in the vehicle system's order)")]
        [SerializeField] private EquipmentCardView[] _cards = new EquipmentCardView[0];

        private readonly List<UnityEngine.Events.UnityAction> _cardHandlers = new List<UnityEngine.Events.UnityAction>();
        private bool _shown;
        private long _balance = -1;
        private int _fleetCount = -1;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public Button OpenButton => _openButton;
        public Button CloseButton => _closeButton;
        public TMP_Text MessageText => _messageText;
        public IReadOnlyList<EquipmentCardView> Cards => _cards;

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
                UnityEngine.Events.UnityAction handler = () => OnBuyClicked(index);
                _cardHandlers.Add(handler);
                if (_cards[i] != null && _cards[i].BuyButton != null)
                {
                    _cards[i].BuyButton.onClick.AddListener(handler);
                }
            }
            SetOpen(false);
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
                if (_cards[i] != null && _cards[i].BuyButton != null)
                {
                    _cards[i].BuyButton.onClick.RemoveListener(_cardHandlers[i]);
                }
            }
        }

        private void LateUpdate()
        {
            if (IsOpen)
            {
                Refresh();
            }
        }

        public void Open()
        {
            SetText(_messageText, "");
            _shown = false;
            SetOpen(true);
            Refresh();
        }

        public void Close()
        {
            SetOpen(false);
        }

        /// <summary>Updates the cards from the game state when the money or the fleet changed (every frame while open; public for tests).</summary>
        public void Refresh()
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            if (vehicles == null || vehicles.Models == null || vehicles.Purchase == null)
            {
                return;
            }
            long balance = EconomySystem.Current != null && EconomySystem.Current.Wallet != null ? EconomySystem.Current.Wallet.Balance : 0;
            int fleetCount = vehicles.Fleet.Count;
            if (_shown && balance == _balance && fleetCount == _fleetCount)
            {
                return;
            }
            IReadOnlyList<EquipmentDefinition> models = vehicles.Models.Cards;
            for (int i = 0; i < _cards.Length; i++)
            {
                EquipmentCardView card = _cards[i];
                if (card == null)
                {
                    continue;
                }
                bool has = i < models.Count;
                if (card.gameObject.activeSelf != has)
                {
                    card.gameObject.SetActive(has);
                }
                if (!has)
                {
                    continue;
                }
                EquipmentDefinition model = models[i];
                int owned = vehicles.Purchase.CountOwned(model.DefinitionId);
                BuyResult check = vehicles.Purchase.CheckBuy(model.DefinitionId);
                if (!_shown || card.Model != model)
                {
                    card.Show(model, owned, check);
                }
                else
                {
                    card.ShowState(owned, check);
                }
            }
            _shown = true;
            _balance = balance;
            _fleetCount = fleetCount;
        }

        private void OnBuyClicked(int index)
        {
            EquipmentCardView card = index < _cards.Length ? _cards[index] : null;
            VehicleSystem vehicles = VehicleSystem.Current;
            if (card == null || card.Model == null || vehicles == null || vehicles.Purchase == null)
            {
                return;
            }
            BuyResult result = vehicles.Purchase.TryBuy(card.Model.DefinitionId, out _);
            SetText(_messageText, ShopFormat.ResultText(result, card.Model.DisplayName));
            _shown = false;
            Refresh();
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            if (_openButton != null && _openButton.gameObject.activeSelf == open)
            {
                _openButton.gameObject.SetActive(!open);
            }
            // STEP 122: only what this window hid comes back (developer buttons stay off in a release build)
            if (open)
            {
                foreach (GameObject target in _hideWhileOpen)
                {
                    if (target != null && target.activeSelf)
                    {
                        target.SetActive(false);
                        _hiddenByMe.Add(target);
                    }
                }
            }
            else
            {
                foreach (GameObject target in _hiddenByMe)
                {
                    if (target != null && !target.activeSelf)
                    {
                        target.SetActive(true);
                    }
                }
                _hiddenByMe.Clear();
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
