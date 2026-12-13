using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Processing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Gold vault window (STEP 085, developer decision: a small window). Opens while the scene's gold vault is selected and shows the
    /// gold stored, the capacity and a bar of how full it is. The status line turns red ("Full") when the vault has no room or the gold
    /// plant is waiting for room. Gold goes in through the gold plant and out only through the sell buttons (STEP 086), which call
    /// <see cref="GoldSale"/> (greyed out with the reason when they cannot sell).
    /// (금 창고 창: 보관량·용량·막대·가득 참 표시)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GoldVaultPanel : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The gold vault building in the scene (its selectable).")]
        [SerializeField] private SelectableObject _vault;

        [Tooltip("The panel object shown while the gold vault is selected.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _storedText;
        [SerializeField] private TMP_Text _capacityText;
        [SerializeField] private TMP_Text _percentText;

        [Tooltip("Bar fill; its right anchor follows how full the vault is.")]
        [SerializeField] private RectTransform _barFill;

        [SerializeField] private Button _closeButton;

        [Tooltip("Sells 100 g of gold (STEP 086).")]
        [SerializeField] private Button _sellSomeButton;
        [SerializeField] private TMP_Text _sellSomeText;

        [Tooltip("Sells all the gold worth whole dollars (STEP 086).")]
        [SerializeField] private Button _sellAllButton;
        [SerializeField] private TMP_Text _sellAllText;

        [Tooltip("Development builds only: fills the vault to 10 g below capacity so the Full screen can be checked on a device.")]
        [SerializeField] private Button _devFillButton;

        [SerializeField] private Color _okColor = new Color(0.45f, 0.9f, 0.45f);
        [SerializeField] private Color _fullColor = new Color(1f, 0.45f, 0.4f);

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public SelectableObject Vault => _vault;
        public TMP_Text StatusText => _statusText;
        public TMP_Text StoredText => _storedText;
        public TMP_Text CapacityText => _capacityText;
        public TMP_Text PercentText => _percentText;
        public RectTransform BarFill => _barFill;
        public Button DevFillButton => _devFillButton;
        public Button SellSomeButton => _sellSomeButton;
        public TMP_Text SellSomeText => _sellSomeText;
        public Button SellAllButton => _sellAllButton;
        public TMP_Text SellAllText => _sellAllText;

        /// <summary>Gold sold by the "Sell 100 g" button, mg.</summary>
        public const long SellSomeMilligrams = 100_000;

        /// <summary>Result of the last sell button press (for tests and the log).</summary>
        public GoldSaleResult LastSale { get; private set; } = GoldSaleResult.Success;

        /// <summary>Gold left free by the development fill button, mg (10 g).</summary>
        public const long DevFillRoom = 10_000;

        private void Awake()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            if (_devFillButton != null)
            {
                // release builds never show it (STEP 085 device check only)
                _devFillButton.gameObject.SetActive(Debug.isDebugBuild);
                _devFillButton.onClick.AddListener(OnDevFillClicked);
            }
            if (_sellSomeButton != null)
            {
                _sellSomeButton.onClick.AddListener(OnSellSomeClicked);
            }
            if (_sellAllButton != null)
            {
                _sellAllButton.onClick.AddListener(OnSellAllClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }
            if (_devFillButton != null)
            {
                _devFillButton.onClick.RemoveListener(OnDevFillClicked);
            }
            if (_sellSomeButton != null)
            {
                _sellSomeButton.onClick.RemoveListener(OnSellSomeClicked);
            }
            if (_sellAllButton != null)
            {
                _sellAllButton.onClick.RemoveListener(OnSellAllClicked);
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
            InventorySystem inventory = InventorySystem.Current;
            GameId vaultId = inventory != null ? inventory.FindStorageFor(ResourceType.Gold) : GameId.None;
            bool open = selected != null && _vault != null && selected == _vault && vaultId.IsValid;
            SetOpen(open);
            if (!open)
            {
                return;
            }
            long amount = inventory.Inventory.GetAmount(vaultId, ResourceType.Gold);
            long capacity = inventory.Inventory.GetCapacity(vaultId, ResourceType.Gold);
            GoldPlantWork plant = ProcessingSystem.Current != null ? ProcessingSystem.Current.GoldPlant : null;
            bool full = amount >= capacity || (plant != null && plant.State == GoldPlantState.VaultFull);

            SetText(_titleText, GoldVaultFormat.Title);
            SetText(_statusText, GoldVaultFormat.StateText(full));
            if (_statusText != null)
            {
                _statusText.color = full ? _fullColor : _okColor;
            }
            SetText(_storedText, GoldVaultFormat.StoredText(amount));
            SetText(_capacityText, GoldVaultFormat.CapacityText(capacity));
            SetText(_percentText, GoldVaultFormat.PercentText(amount, capacity));
            if (_barFill != null)
            {
                float ratio = GoldVaultFormat.FillRatio(amount, capacity);
                if (!Mathf.Approximately(_barFill.anchorMax.x, ratio))
                {
                    _barFill.anchorMax = new Vector2(ratio, _barFill.anchorMax.y);
                }
            }
            GoldSale sale = EconomySystem.Current != null ? EconomySystem.Current.GoldSale : null;
            if (sale != null)
            {
                GoldSaleResult some = sale.Check(SellSomeMilligrams);
                SetButton(_sellSomeButton, _sellSomeText, some == GoldSaleResult.Success,
                    GoldVaultFormat.SellSomeText(some, SellSomeMilligrams, sale.ValueOf(SellSomeMilligrams)));
                long all = sale.SellableMilligrams(amount);
                GoldSaleResult allCheck = all > 0 ? sale.Check(all) : GoldSaleResult.NotEnoughGold;
                SetButton(_sellAllButton, _sellAllText, allCheck == GoldSaleResult.Success,
                    GoldVaultFormat.SellAllText(allCheck, sale.ValueOf(all)));
            }
        }

        /// <summary>Development builds only: tops the vault up to <see cref="DevFillRoom"/> below capacity through the central inventory.
        /// Public for tests.</summary>
        public void OnDevFillClicked()
        {
            InventorySystem inventory = InventorySystem.Current;
            if (!Debug.isDebugBuild || inventory == null || inventory.Inventory == null)
            {
                return;
            }
            GameId vaultId = inventory.FindStorageFor(ResourceType.Gold);
            if (!vaultId.IsValid)
            {
                return;
            }
            long add = inventory.Inventory.GetCapacity(vaultId, ResourceType.Gold) - DevFillRoom
                - inventory.Inventory.GetAmount(vaultId, ResourceType.Gold);
            if (add > 0)
            {
                InventoryResult result = inventory.Inventory.TryAdd(inventory.NewTransactionId(), vaultId, ResourceType.Gold, add, "dev.fill_vault");
                GameLog.Warning("UI", "Development fill of the gold vault: +" + add + " mg (" + result + ").");
            }
            Refresh();
        }

        /// <summary>Sells 100 g (the "Sell 100 g" button). Public for tests.</summary>
        public void OnSellSomeClicked() => Sell(SellSomeMilligrams);

        /// <summary>Sells all the gold worth whole dollars (the "Sell all" button). Public for tests.</summary>
        public void OnSellAllClicked()
        {
            GoldSale sale = EconomySystem.Current != null ? EconomySystem.Current.GoldSale : null;
            Sell(sale != null ? sale.SellableMilligrams(sale.GoldInVault) : 0);
        }

        private void Sell(long milligrams)
        {
            EconomySystem economy = EconomySystem.Current;
            GoldSale sale = economy != null ? economy.GoldSale : null;
            if (sale == null || !IsOpen)
            {
                return;
            }
            LastSale = milligrams > 0 ? sale.TrySell(economy.NewTransactionId(), milligrams, out _) : GoldSaleResult.NotEnoughGold;
            Refresh();
        }

        private static void SetButton(Button button, TMP_Text text, bool interactable, string label)
        {
            if (button != null && button.interactable != interactable)
            {
                button.interactable = interactable;
            }
            SetText(text, label);
        }

        private void OnCloseClicked()
        {
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
            Refresh();
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
