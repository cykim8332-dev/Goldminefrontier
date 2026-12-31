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
        [Tooltip("STEP 123-B: thin health bar under the line (green / yellow / red).")]
        [SerializeField] private UiBar _healthBar;

        public TMP_Text NameText => _nameText;
        public UiBar HealthBar => _healthBar;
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

        /// <summary>STEP 123-B: fills the health bar in the rule colour (no bar in the scene = nothing happens).</summary>
        public void SetHealth(int health, int maxHealth)
        {
            if (_healthBar != null)
            {
                _healthBar.Show(GuardFormat.HealthFill(health, maxHealth), GuardFormat.HealthColor(health, maxHealth));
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
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
