using System;
using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The shared look of every screen (STEP 120, developer decision: dark steel panels with yellow accents, Oswald + Noto Sans KR,
    /// Material Symbols icons — UI_GUIDE.md). Screens never write colours, fonts or sizes themselves: the Themed* parts read them
    /// from this one asset, so changing a value here changes every screen.
    /// (모든 화면의 공통 모습: 색·글꼴·글자 크기·간격·터치 크기·창 전환 시간. 여기만 고치면 모든 화면이 바뀜)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        [Header("Colours (sRGB)")]
        [SerializeField] private Color _panel = new Color32(0x1E, 0x22, 0x26, 0xF2);
        [SerializeField] private Color _panelHeader = new Color32(0x2A, 0x2F, 0x35, 0xFF);
        [SerializeField] private Color _accent = new Color32(0xE3, 0xA2, 0x1A, 0xFF);
        [SerializeField] private Color _gold = new Color32(0xFF, 0xC8, 0x3D, 0xFF);
        [SerializeField] private Color _money = new Color32(0x6F, 0xD3, 0x6B, 0xFF);
        [SerializeField] private Color _danger = new Color32(0xC0, 0x34, 0x2B, 0xFF);
        [SerializeField] private Color _secondary = new Color32(0x3A, 0x40, 0x48, 0xFF);
        [SerializeField] private Color _text = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        [SerializeField] private Color _textMuted = new Color32(0xAE, 0xB4, 0xBB, 0xFF);
        [SerializeField] private Color _textOnAccent = new Color32(0x1B, 0x1D, 0x20, 0xFF);

        [Header("Fonts")]
        [Tooltip("Titles, headings, numbers and button labels (Oswald SemiBold, falls back to the body font for Korean).")]
        [SerializeField] private TMP_FontAsset _headingFont;
        [Tooltip("Body and small text (Noto Sans KR — English, numbers and Korean).")]
        [SerializeField] private TMP_FontAsset _bodyFont;
        [Tooltip("Icons (Material Symbols Outlined, only the icons of UiIcon).")]
        [SerializeField] private TMP_FontAsset _iconFont;

        [Header("Text sizes (reference screen 1920 x 1080)")]
        [SerializeField] private float _titleSize = 40f;
        [SerializeField] private float _headingSize = 32f;
        [SerializeField] private float _bodySize = 28f;
        [SerializeField] private float _smallSize = 22f;
        [SerializeField] private float _numberSize = 36f;
        [SerializeField] private float _buttonLabelSize = 32f;
        [Tooltip("Auto-sized text may shrink to this share of its size on narrow screens.")]
        [SerializeField, Range(0.4f, 1f)] private float _autoSizeMinimum = 0.6f;

        [Header("Layout")]
        [Tooltip("Smallest button side: 96 of 1080 is about 9 mm on a 6.5 inch phone.")]
        [SerializeField] private float _minTouchSize = 96f;
        [SerializeField] private float _gap = 16f;
        [SerializeField] private float _margin = 24f;
        [SerializeField] private float _iconSize = 44f;

        [Header("Window transition (real time — the same when paused or fast)")]
        [SerializeField] private float _openSeconds = 0.15f;
        [SerializeField] private float _closeSeconds = 0.1f;
        [SerializeField, Range(0.5f, 1f)] private float _openStartScale = 0.96f;

        public TMP_FontAsset HeadingFont => _headingFont;
        public TMP_FontAsset BodyFont => _bodyFont;
        public TMP_FontAsset IconFont => _iconFont;
        public float AutoSizeMinimum => _autoSizeMinimum;
        public float MinTouchSize => _minTouchSize;
        public float Gap => _gap;
        public float Margin => _margin;
        public float IconSize => _iconSize;
        public float OpenSeconds => _openSeconds;
        public float CloseSeconds => _closeSeconds;
        public float OpenStartScale => _openStartScale;

        public Color ColorOf(UiColorRole role)
        {
            switch (role)
            {
                case UiColorRole.Panel: return _panel;
                case UiColorRole.PanelHeader: return _panelHeader;
                case UiColorRole.Accent: return _accent;
                case UiColorRole.Gold: return _gold;
                case UiColorRole.Money: return _money;
                case UiColorRole.Danger: return _danger;
                case UiColorRole.Secondary: return _secondary;
                case UiColorRole.Text: return _text;
                case UiColorRole.TextMuted: return _textMuted;
                case UiColorRole.TextOnAccent: return _textOnAccent;
                default: throw new ArgumentOutOfRangeException(nameof(role), role, null);
            }
        }

        public float SizeOf(TextRole role)
        {
            switch (role)
            {
                case TextRole.Title: return _titleSize;
                case TextRole.Heading: return _headingSize;
                case TextRole.Body: return _bodySize;
                case TextRole.Small: return _smallSize;
                case TextRole.Number: return _numberSize;
                case TextRole.ButtonLabel: return _buttonLabelSize;
                default: throw new ArgumentOutOfRangeException(nameof(role), role, null);
            }
        }

        public TMP_FontAsset FontOf(TextRole role) => role == TextRole.Body || role == TextRole.Small ? _bodyFont : _headingFont;

        /// <summary>Background colour of a button.</summary>
        public Color ButtonColorOf(ButtonRole role)
        {
            switch (role)
            {
                case ButtonRole.Primary: return _accent;
                case ButtonRole.Danger: return _danger;
                default: return _secondary;
            }
        }

        /// <summary>Label colour of a button (dark on yellow, white on the others).</summary>
        public Color ButtonTextOf(ButtonRole role) => role == ButtonRole.Primary ? _textOnAccent : _text;

        /// <summary>WCAG contrast ratio of two colours (1 = same, 21 = black on white); text should reach 4.5.</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a);
            float lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static float Luminance(Color c)
        {
            return 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        }

        private static float Linear(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);

        /// <summary>The text character that draws an icon in <see cref="IconFont"/>.</summary>
        public static string Glyph(UiIcon icon) => char.ConvertFromUtf32((int)icon);
    }
}
