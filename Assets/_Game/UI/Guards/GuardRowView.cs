using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>One guard line in the guard post window (STEP 100): name, health · state · wage, and a Fire button. (경비원 한 줄)</summary>
    [DisallowMultipleComponent]
    public sealed class GuardRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _infoText;
        [SerializeField] private Button _fireButton;

        public TMP_Text NameText => _nameText;
        public TMP_Text InfoText => _infoText;
        public Button FireButton => _fireButton;

        /// <summary>Shows the row with these texts.</summary>
        public void Show(string name, string info, bool canFire)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            SetText(_nameText, name);
            SetText(_infoText, info);
            if (_fireButton != null)
            {
                _fireButton.interactable = canFire;
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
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
