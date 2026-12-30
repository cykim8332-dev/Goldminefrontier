using System;
using System.Linq;
using GoldMineFrontier.Editor;
using GoldMineFrontier.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 120: the shared UI look (UI_GUIDE.md) — every colour is set and text stays readable on its background, the sizes keep
    /// their order and the touch size, the window transition is short, and the three fonts have what the game writes: Oswald the
    /// English letters and numbers (falling back to Noto Sans KR), Noto Sans KR also Korean, the icon font every icon.
    /// (공통 UI 규격: 색 대비·글자 크기 순서·터치 크기·전환 시간·글꼴에 필요한 글자와 아이콘이 있음)
    /// </summary>
    public class UiThemeTests
    {
        private const float ReadableContrast = 4.5f; // WCAG AA for normal text

        private static UiTheme Theme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath);
            Assert.IsNotNull(theme, UiThemeSetup.ThemePath);
            return theme;
        }

        [Test]
        public void EveryColour_IsSet_AndTextIsReadable()
        {
            UiTheme theme = Theme();
            foreach (UiColorRole role in Enum.GetValues(typeof(UiColorRole)))
            {
                Assert.Greater(theme.ColorOf(role).a, 0.5f, role + " is visible");
            }
            Color panel = theme.ColorOf(UiColorRole.Panel);
            foreach (UiColorRole text in new[] { UiColorRole.Text, UiColorRole.TextMuted, UiColorRole.Money, UiColorRole.Gold, UiColorRole.Accent })
            {
                Assert.GreaterOrEqual(UiTheme.Contrast(theme.ColorOf(text), panel), ReadableContrast, text + " on a panel");
                Assert.GreaterOrEqual(UiTheme.Contrast(theme.ColorOf(text), theme.ColorOf(UiColorRole.PanelHeader)), ReadableContrast, text + " on a header");
            }
            foreach (ButtonRole role in Enum.GetValues(typeof(ButtonRole)))
            {
                Assert.GreaterOrEqual(UiTheme.Contrast(theme.ButtonTextOf(role), theme.ButtonColorOf(role)), ReadableContrast, role + " button label");
            }
        }

        [Test]
        public void Contrast_MatchesTheKnownValues()
        {
            Assert.AreEqual(21f, UiTheme.Contrast(Color.black, Color.white), 0.01f);
            Assert.AreEqual(1f, UiTheme.Contrast(Color.grey, Color.grey), 0.001f);
        }

        [Test]
        public void Sizes_KeepTheirOrder_AndButtonsAreEasyToTouch()
        {
            UiTheme theme = Theme();
            Assert.Greater(theme.SizeOf(TextRole.Title), theme.SizeOf(TextRole.Heading));
            Assert.Greater(theme.SizeOf(TextRole.Heading), theme.SizeOf(TextRole.Body));
            Assert.Greater(theme.SizeOf(TextRole.Body), theme.SizeOf(TextRole.Small));
            Assert.GreaterOrEqual(theme.SizeOf(TextRole.Small) * theme.AutoSizeMinimum, 12f, "auto size never shrinks below 12");
            Assert.GreaterOrEqual(theme.MinTouchSize, 96f, "about 9 mm on the phone");
            Assert.LessOrEqual(theme.OpenSeconds, 0.3f, "windows open quickly");
            Assert.LessOrEqual(theme.CloseSeconds, 0.3f);
            Assert.Greater(theme.OpenStartScale, 0.8f);
        }

        [Test]
        public void Fonts_HaveWhatTheGameWrites()
        {
            UiTheme theme = Theme();
            Assert.IsNotNull(theme.HeadingFont, "heading font");
            Assert.IsNotNull(theme.BodyFont, "body font");
            Assert.IsNotNull(theme.IconFont, "icon font");
            Assert.IsTrue(theme.HeadingFont.HasCharacters(UiThemeSetup.Latin, out uint[] missing), "Oswald letters: " + Missing(missing));
            Assert.IsTrue(theme.BodyFont.HasCharacters(UiThemeSetup.Latin, out missing), "Noto letters: " + Missing(missing));
            string icons = string.Concat(Enum.GetValues(typeof(UiIcon)).Cast<UiIcon>().Select(UiTheme.Glyph));
            Assert.IsTrue(theme.IconFont.HasCharacters(icons, out missing), "icons: " + Missing(missing));
            CollectionAssert.Contains(theme.HeadingFont.fallbackFontAssetTable, theme.BodyFont, "Korean in a title falls back to Noto Sans KR");
            Assert.AreEqual(AtlasPopulationMode.Static, theme.HeadingFont.atlasPopulationMode, "only the finished atlas goes into the app");
            Assert.AreEqual(AtlasPopulationMode.Static, theme.IconFont.atlasPopulationMode);
            Assert.AreEqual(AtlasPopulationMode.Dynamic, theme.BodyFont.atlasPopulationMode, "Korean letters are made when needed (STEP 126)");
        }

        [Test]
        public void BodyFontFile_HasKorean()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(UiThemeSetup.FontFolder + "/NotoSansKR-Variable.ttf");
            Assert.IsNotNull(font);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(font));
            foreach (char c in "광부 금 채굴 경비 도둑")
            {
                if (c != ' ')
                {
                    Assert.IsTrue(FontEngine.TryGetGlyphIndex(c, out uint index) && index != 0, "Korean " + c);
                }
            }
        }

        [Test]
        public void FontLicences_AreKeptNextToTheFonts()
        {
            foreach (string file in new[] { "Oswald-OFL.txt", "NotoSansKR-OFL.txt", "MaterialSymbols-LICENSE.txt" })
            {
                Assert.IsTrue(System.IO.File.Exists(UiThemeSetup.FontFolder + "/" + file), file);
            }
        }

        private static string Missing(uint[] missing) => missing == null ? "" : string.Join(",", missing.Select(m => m.ToString("X")));
    }
}
