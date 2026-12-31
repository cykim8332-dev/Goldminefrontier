using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Gives a text its font, size and colour from the <see cref="UiTheme"/> (STEP 120). Auto-sized texts keep auto size: the theme
    /// size becomes the largest size and they may shrink to <see cref="UiTheme.AutoSizeMinimum"/> of it. Texts whose colour is chosen
    /// by their screen (green paid / red owed notices, STEP 121) switch <c>_setColor</c> off and keep it.
    /// (글자에 테마의 글꼴·크기·색을 줌)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ThemedText : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private TextRole _role = TextRole.Body;
        [SerializeField] private UiColorRole _color = UiColorRole.Text;
        [Tooltip("Off = the screen code chooses the colour (only font and size come from the theme).")]
        [SerializeField] private bool _setColor = true;

        public UiTheme Theme => _theme;
        public TextRole Role => _role;
        public UiColorRole ColorRole => _color;
        public bool SetsColor => _setColor;

        /// <summary>A title, heading, button or number text (not body or small text): bold in Korean (STEP 126-B).</summary>
        public bool IsTitle => _role != TextRole.Body && _role != TextRole.Small;

        /// <summary>Sets the parts (the setup menu calls this) and applies them.</summary>
        public void Set(UiTheme theme, TextRole role, UiColorRole color, bool setColor = true)
        {
            _theme = theme;
            _role = role;
            _color = color;
            _setColor = setColor;
            Apply();
        }

        /// <summary>Changes only the colour (for example a value that turns red).</summary>
        public void SetColor(UiColorRole color)
        {
            _color = color;
            Apply();
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                LanguageSettings.Changed += Apply;
            }
            Apply();
        }

        private void OnDisable() => LanguageSettings.Changed -= Apply;

        public void Apply()
        {
            var text = GetComponent<TMP_Text>();
            if (_theme == null || text == null)
            {
                return;
            }
            TMP_FontAsset font = _theme.FontOf(_role);
            if (font != null && text.font != font)
            {
                text.font = font;
            }
            float size = _theme.SizeOf(_role);
            if (text.enableAutoSizing)
            {
                text.fontSizeMax = size;
                text.fontSizeMin = Mathf.Round(size * _theme.AutoSizeMinimum);
            }
            else
            {
                text.fontSize = size;
            }
            if (_setColor)
            {
                text.color = _theme.ColorOf(_color);
            }
            // STEP 126-B: Korean letters come from the regular Noto next to bold Oswald, so title texts are bold in Korean —
            // also the ones the windows write themselves
            Loc.StyleTitle(text);
        }
    }
}
