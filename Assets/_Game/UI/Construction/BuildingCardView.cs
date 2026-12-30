using GoldMineFrontier.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>One building card in the build menu (STEP 092): name, cost, size, upkeep and a "Place" button. (건설 메뉴 건물 카드)</summary>
    [DisallowMultipleComponent]
    public sealed class BuildingCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _infoText;
        [SerializeField] private Button _chooseButton;

        public BuildingDefinition Card { get; private set; }
        public Button ChooseButton => _chooseButton;
        public TMP_Text NameText => _nameText;
        public TMP_Text InfoText => _infoText;

        public void Show(BuildingDefinition card)
        {
            Card = card;
            if (_nameText != null)
            {
                _nameText.text = Loc.T(card.DisplayName);
            }
            if (_infoText != null)
            {
                _infoText.text = BuildFormat.InfoText(card);
            }
        }
    }
}
