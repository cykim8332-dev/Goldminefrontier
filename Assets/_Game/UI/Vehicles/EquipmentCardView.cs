using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// One equipment model card in the shop (STEP 070): placeholder picture (kind color), name, kind, performance, fuel and tank,
    /// upkeep, needed technique, owned / limit and the buy button. Only displays; the panel does the buying.
    /// (장비 카드: 임시 그림·이름·종류·성능·연료·유지비·필요 기술력·보유 수·구매 버튼)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentCardView : MonoBehaviour
    {
        [SerializeField] private Image _picture;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _kindText;
        [SerializeField] private TMP_Text _performanceText;
        [SerializeField] private TMP_Text _fuelText;
        [SerializeField] private TMP_Text _upkeepText;
        [SerializeField] private TMP_Text _techniqueText;
        [SerializeField] private TMP_Text _ownedText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _buyButtonText;

        /// <summary>The model shown, or null.</summary>
        public EquipmentDefinition Model { get; private set; }

        public Button BuyButton => _buyButton;
        public TMP_Text BuyButtonText => _buyButtonText;
        public TMP_Text NameText => _nameText;
        public TMP_Text KindText => _kindText;
        public TMP_Text PerformanceText => _performanceText;
        public TMP_Text FuelText => _fuelText;
        public TMP_Text UpkeepText => _upkeepText;
        public TMP_Text TechniqueText => _techniqueText;
        public TMP_Text OwnedText => _ownedText;

        /// <summary>Shows a model with how many are owned and what pressing buy would do now.</summary>
        public void Show(EquipmentDefinition model, int owned, BuyResult check)
        {
            Model = model;
            if (_picture != null)
            {
                _picture.color = ShopFormat.KindColor(model.Category);
            }
            SetText(_nameText, Loc.T(model.DisplayName));
            SetText(_kindText, ShopFormat.KindText(model.Category));
            SetText(_performanceText, ShopFormat.PerformanceText(model));
            SetText(_fuelText, ShopFormat.FuelText(model));
            SetText(_upkeepText, ShopFormat.UpkeepText(model.MaintenancePerDay));
            SetText(_techniqueText, ShopFormat.TechniqueText(model.RequiredTechnique));
            ShowState(owned, check);
        }

        /// <summary>Updates the owned count and the buy button (money or fleet changed).</summary>
        public void ShowState(int owned, BuyResult check)
        {
            if (Model == null)
            {
                return;
            }
            SetText(_ownedText, ShopFormat.OwnedText(owned, Model.MaxOwned));
            SetText(_buyButtonText, ShopFormat.BuyButtonText(check, Model.PurchasePrice));
            if (_buyButton != null)
            {
                _buyButton.interactable = check == BuyResult.Success;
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
