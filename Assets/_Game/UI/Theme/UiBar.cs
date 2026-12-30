using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// A bar with a number (STEP 122): the track is the theme's Secondary grey, the fill grows from the left to the given fraction in
    /// the given colour role, and an optional text shows the number. The screen decides the fraction, colour and text; the bar only
    /// draws them and skips unchanged values, so it can be called every frame.
    /// (막대 + 숫자: 바탕은 회색, 채움은 왼쪽부터 비율만큼 지정한 색으로. 값이 같으면 다시 그리지 않음)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class UiBar : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private RectTransform _fill;
        [Tooltip("Optional number next to or above the bar.")]
        [SerializeField] private TMP_Text _text;
        [SerializeField] private UiColorRole _fillColor = UiColorRole.Accent;
        [SerializeField] [Range(0f, 1f)] private float _fraction;

        private Image _fillImage;

        public UiTheme Theme => _theme;
        public RectTransform Fill => _fill;
        public TMP_Text Text => _text;
        public float Fraction => _fraction;
        public UiColorRole FillColor => _fillColor;

        /// <summary>Connects the parts (setup only).</summary>
        public void Set(UiTheme theme, RectTransform fill, TMP_Text text, UiColorRole fillColor)
        {
            _theme = theme;
            _fill = fill;
            _text = text;
            _fillColor = fillColor;
            _fillImage = null;
            Apply();
        }

        /// <summary>Shows a fraction (clamped to 0..1) in a colour, and the text when one is given.</summary>
        public void Show(float fraction, UiColorRole color, string text = null)
        {
            fraction = Mathf.Clamp01(float.IsNaN(fraction) ? 0f : fraction);
            if (!Mathf.Approximately(fraction, _fraction) || color != _fillColor)
            {
                _fraction = fraction;
                _fillColor = color;
                Apply();
            }
            if (text != null && _text != null && _text.text != text)
            {
                _text.text = text;
            }
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            if (_theme == null)
            {
                return;
            }
            var track = GetComponent<Image>();
            if (track != null)
            {
                track.color = _theme.ColorOf(UiColorRole.Secondary);
            }
            if (_fill != null)
            {
                _fill.anchorMin = Vector2.zero;
                _fill.anchorMax = new Vector2(_fraction, 1f);
                _fill.offsetMin = Vector2.zero;
                _fill.offsetMax = Vector2.zero;
                if (_fillImage == null)
                {
                    _fillImage = _fill.GetComponent<Image>();
                }
                if (_fillImage != null)
                {
                    _fillImage.color = _theme.ColorOf(_fillColor);
                }
            }
        }
    }
}
