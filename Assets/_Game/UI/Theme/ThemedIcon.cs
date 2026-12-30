using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>Draws one icon (a character of the icon font) in a theme colour (STEP 120). (아이콘 하나를 테마 색으로 그림)</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ThemedIcon : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private UiIcon _icon = UiIcon.Info;
        [SerializeField] private UiColorRole _color = UiColorRole.Text;

        public UiTheme Theme => _theme;
        public UiIcon Icon => _icon;

        public void Set(UiTheme theme, UiIcon icon, UiColorRole color)
        {
            _theme = theme;
            _icon = icon;
            _color = color;
            Apply();
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            var text = GetComponent<TMP_Text>();
            if (_theme == null || text == null)
            {
                return;
            }
            if (_theme.IconFont != null && text.font != _theme.IconFont)
            {
                text.font = _theme.IconFont;
            }
            string glyph = UiTheme.Glyph(_icon);
            if (text.text != glyph)
            {
                text.text = glyph;
            }
            text.enableAutoSizing = false;
            text.fontSize = _theme.IconSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.color = _theme.ColorOf(_color);
        }
    }
}
