using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Gives a button the look of its kind from the <see cref="UiTheme"/> (STEP 120, UI_GUIDE.md 4): background colour, a darker
    /// colour while pressed, greyed out when it cannot be used, and the label colour. The close button shows the close icon.
    /// Only the look changes — what the button does stays in its screen.
    /// (버튼 종류에 맞는 모습: 바탕색·눌렀을 때·못 쓸 때 흐리게·글자 색, 닫기 버튼은 X 아이콘)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ThemedButton : MonoBehaviour
    {
        public static readonly Color PressedTint = new Color(0.78f, 0.78f, 0.78f, 1f);
        public static readonly Color DisabledTint = new Color(0.55f, 0.55f, 0.55f, 0.75f);

        [SerializeField] private UiTheme _theme;
        [SerializeField] private ButtonRole _role = ButtonRole.Primary;

        public UiTheme Theme => _theme;
        public ButtonRole Role => _role;

        public void Set(UiTheme theme, ButtonRole role)
        {
            _theme = theme;
            _role = role;
            Apply();
        }

        /// <summary>Changes only the kind (STEP 122: the chosen sort button turns yellow); no change, no redraw.</summary>
        public void SetRole(ButtonRole role)
        {
            if (role != _role)
            {
                _role = role;
                Apply();
            }
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            var button = GetComponent<Button>();
            if (_theme == null || button == null)
            {
                return;
            }
            if (button.targetGraphic != null)
            {
                button.targetGraphic.color = _theme.ButtonColorOf(_role);
            }
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = PressedTint;
            colors.disabledColor = DisabledTint;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;

            TMP_Text label = GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                return;
            }
            label.color = _theme.ButtonTextOf(_role);
            if (_role == ButtonRole.Close && _theme.IconFont != null)
            {
                label.font = _theme.IconFont;
                label.text = UiTheme.Glyph(UiIcon.Close);
                label.enableAutoSizing = false;
                label.fontSize = _theme.IconSize;
                label.alignment = TextAlignmentOptions.Center;
            }
            else if (_theme.HeadingFont != null)
            {
                label.font = _theme.HeadingFont;
                if (label.enableAutoSizing)
                {
                    label.fontSizeMax = _theme.SizeOf(TextRole.ButtonLabel);
                    label.fontSizeMin = Mathf.Round(_theme.SizeOf(TextRole.ButtonLabel) * _theme.AutoSizeMinimum);
                }
                else
                {
                    label.fontSize = _theme.SizeOf(TextRole.ButtonLabel);
                }
            }
        }
    }
}
