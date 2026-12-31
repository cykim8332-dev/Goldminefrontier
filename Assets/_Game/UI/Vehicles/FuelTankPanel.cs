using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Fuel tank window (STEP 075, developer decision: tap the fuel tank building to buy fuel). Opens while the scene's fuel tank is
    /// selected (same place as the vein and equipment windows) and shows the fuel in stock, the price per litre and a button that
    /// buys one pack through <see cref="EquipmentService.TryBuyFuel"/> (greyed out with the reason when it cannot).
    /// (연료 탱크 창: 연료 탱크를 누르면 열림 — 저장량·가격·Buy 100 L 버튼)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FuelTankPanel : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The fuel tank building in the scene (its selectable).")]
        [SerializeField] private SelectableObject _fuelTank;

        [Tooltip("The panel object shown while the fuel tank is selected.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _stockText;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _buyText;
        [SerializeField] private Button _closeButton;

        [Tooltip("Opening and closing of the window (STEP 120). Empty = it just appears and disappears.")]
        [SerializeField] private UiPanelTransition _transition;

        /// <summary>Open, and not fading out.</summary>
        public bool IsOpen => _panel != null && _panel.activeSelf && (_transition == null || !_transition.IsClosing);
        public GameObject Panel => _panel;
        public UiPanelTransition Transition => _transition;
        public SelectableObject FuelTank => _fuelTank;
        public TMP_Text StockText => _stockText;
        public TMP_Text PriceText => _priceText;
        public Button BuyButton => _buyButton;
        public TMP_Text BuyText => _buyText;

        /// <summary>Why the last purchase did not happen, or null (for tests and the log).</summary>
        public string LastMessage { get; private set; }

        private void Awake()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.AddListener(OnBuyClicked);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            SetOpen(false, true);
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveListener(OnBuyClicked);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Opens, updates or closes the window for the current selection (every frame; public for tests).</summary>
        public void Refresh()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SelectableObject selected = _selection != null ? _selection.Current : null;
            EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
            bool open = selected != null && _fuelTank != null && selected == _fuelTank && service != null;
            if (open != IsOpen)
            {
                LastMessage = null;
                SetOpen(open);
            }
            if (!open)
            {
                return;
            }
            SetText(_titleText, FuelTankFormat.Title);
            SetText(_statusText, FuelTankFormat.Status);
            SetText(_stockText, FuelTankFormat.StockText(service.FuelInStock(), service.FuelStockCapacity()));
            SetText(_priceText, FuelTankFormat.PriceText(service.Rules.FuelPackMilliliters, service.Rules.FuelPackPrice));
            ServiceResult check = service.CheckBuyFuel();
            SetText(_buyText, FuelTankFormat.BuyText(check, service.Rules.FuelPackMilliliters, service.Rules.FuelPackPrice));
            if (_buyButton != null)
            {
                _buyButton.interactable = check == ServiceResult.Success;
            }
        }

        /// <summary>Buys one pack of fuel (the Buy button calls this).</summary>
        public void OnBuyClicked()
        {
            EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
            if (service != null && IsOpen)
            {
                LastMessage = EquipmentInfoFormat.ServiceProblemText(service.TryBuyFuel());
            }
            Refresh();
        }

        private void OnCloseClicked()
        {
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
            Refresh();
        }

        private void SetOpen(bool open, bool instant = false)
        {
            if (_transition != null && _transition.gameObject == _panel)
            {
                if (open)
                {
                    _transition.Show();
                }
                else if (_panel.activeSelf)
                {
                    if (instant)
                    {
                        _panel.SetActive(false);
                    }
                    else
                    {
                        _transition.Hide();
                    }
                }
                return;
            }
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
