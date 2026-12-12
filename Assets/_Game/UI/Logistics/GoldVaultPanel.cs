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
    /// plant is waiting for room. Read only: gold goes in through the gold plant and out by selling (STEP 086).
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
