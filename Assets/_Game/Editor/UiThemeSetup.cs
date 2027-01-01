using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Makes the shared UI look of STEP 120 (developer decisions, UI_GUIDE.md): the three font assets (Oswald for titles and numbers,
    /// Noto Sans KR for body text and Korean, Material Symbols for icons), the <see cref="UiTheme"/> asset, and applies it to the two
    /// sample screens — the top bar (icons, number font, speed buttons) and the fuel tank window (panel, title, rows, buttons, opening
    /// and closing). STEP 121: menu buttons and notices; STEP 122-A: the worker windows (<see cref="WorkerUiSetup"/>); STEP 122-B: shop, equipment, vein, stats and alerts (<see cref="ManagementUiSetup"/>).
    /// Only the look changes. Running it again changes nothing.
    /// Menu: Tools > Gold Mine Frontier > Set Up UI Theme (with TestMine open).
    /// (공통 UI 모습: 글꼴 3개·테마 파일을 만들고 상단 바와 연료 탱크 창에 적용. 모습만 바뀜, 다시 실행해도 바뀌는 것 없음)
    /// </summary>
    public static class UiThemeSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up UI Theme";
        public const string FontFolder = "Assets/_Game/Art/Fonts";
        public const string ThemePath = "Assets/_Game/UI/Theme/UiTheme.asset";
        public const string HeadingFontPath = FontFolder + "/Oswald SDF.asset";
        public const string BodyFontPath = FontFolder + "/NotoSansKR SDF.asset";
        public const string IconFontPath = FontFolder + "/MaterialSymbols SDF.asset";
        public const string AccentLineName = "ThemeAccentLine";
        public const float AccentLineHeight = 4f;
        public const float TopBarIconWidth = 56f;
        public const float TodayTextWidth = 220f;

        /// <summary>
        /// STEP 131: today's gold never gets narrower than this (it used to shrink to about 57 at 16:9 and show only "오늘 +"):
        /// at the smallest auto size (22) "오늘 +1,234.56 g" is about 147 wide and "+1,234.56 g today" about 154.
        /// </summary>
        public const float TodayTextMinWidth = 160f;
        public const float MenuIconWidth = 64f;

        /// <summary>The menu buttons along the bottom and their icons (STEP 121).</summary>
        public static readonly (string Name, UiIcon Icon)[] MenuButtons =
        {
            ("HireButton", UiIcon.Hire),
            ("CrewButton", UiIcon.Crew),
            ("ShopButton", UiIcon.Shop),
            ("StatsButton", UiIcon.Stats),
            ("BuildButton", UiIcon.Build)
        };

        private static readonly string[] Notices = { "PayrollNotice", "CostsNotice", "BuildNotice" };

        /// <summary>English letters, numbers and the signs the game writes (all font assets have them from the start).</summary>
        public static readonly string Latin = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()) + "·×°–—…•"; // arrows and the rest come from Noto Sans KR (fallback)

        private static readonly (string Name, UiIcon Icon, UiColorRole Color)[] TopBarIcons =
        {
            ("MoneyText", UiIcon.Money, UiColorRole.Money),
            ("TimeText", UiIcon.Time, UiColorRole.TextMuted),
            ("GoldText", UiIcon.Gold, UiColorRole.Gold),
            ("OreText", UiIcon.Ore, UiColorRole.TextMuted)
        };

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log("[UI] Set Up UI Theme: " + (changes.Count == 0 ? "nothing to change" : string.Join(", ", changes)));
        }

        /// <summary>Makes the fonts and theme and dresses the sample screens (TestMine must be open); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(SiteModelSetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + SiteModelSetup.ScenePath + " first.");
            }
            var changes = new List<string>();
            // STEP 126-B (KI-039): static — Set Up Localization draws the 2,350 common Hangul and the Latin letters into it; kept static here
            TMP_FontAsset body = FontAsset(BodyFontPath, FontFolder + "/NotoSansKR-Variable.ttf", 48, 5, 1024, true, "", true, changes);
            TMP_FontAsset heading = FontAsset(HeadingFontPath, FontFolder + "/Oswald-SemiBold.ttf", 64, 6, 1024, false, Latin, true, changes);
            string icons = string.Concat(Enum.GetValues(typeof(UiIcon)).Cast<UiIcon>().Select(UiTheme.Glyph));
            TMP_FontAsset icon = FontAsset(IconFontPath, FontFolder + "/MaterialSymbolsOutlined-Variable.ttf", 64, 6, 512, false, icons, true, changes);
            if (heading.fallbackFontAssetTable.RemoveAll(f => f == null) > 0)
            {
                EditorUtility.SetDirty(heading);
                changes.Add("Oswald fallback cleaned");
            }
            if (!heading.fallbackFontAssetTable.Contains(body))
            {
                heading.fallbackFontAssetTable.Add(body); // Korean in a title or button falls back to Noto Sans KR
                EditorUtility.SetDirty(heading);
                changes.Add("Oswald falls back to Noto Sans KR");
            }
            UiTheme theme = Theme(heading, body, icon, changes);
            AssetDatabase.SaveAssets();

            bool sceneChanged = false;
            Transform safe = scene.GetRootGameObjects().Select(r => r.transform.Find("SafeArea")).FirstOrDefault(t => t != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            sceneChanged |= DressTopBar(safe.Find("TopBar"), theme, changes);
            sceneChanged |= FitNarrowScreens(safe, changes); // STEP 131
            sceneChanged |= DressFuelTankPanel(safe, theme, changes);
            sceneChanged |= DressMenuButtons(safe, theme, changes);
            sceneChanged |= DressNoticesAndBanners(safe, theme, changes);
            sceneChanged |= WorkerUiSetup.Dress(safe, theme, changes); // STEP 122-A
            sceneChanged |= ManagementUiSetup.Dress(safe, theme, changes); // STEP 122-B
            sceneChanged |= ConstructionUiSetup.Dress(safe, theme, changes); // STEP 123-A
            sceneChanged |= FacilityUiSetup.Dress(safe, theme, changes); // STEP 123-B
            sceneChanged |= Reapply(safe, theme, changes);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        // ------------------------------------------------------------------ assets

        private static TMP_FontAsset FontAsset(string path, string fontPath, int pointSize, int padding, int atlasSize, bool dynamic,
            string characters, bool keepStatic, List<string> changes)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath) ?? throw new InvalidOperationException("missing " + fontPath);
                asset = TMP_FontAsset.CreateFontAsset(font, pointSize, padding, GlyphRenderMode.SDFAA, atlasSize, atlasSize,
                    AtlasPopulationMode.Dynamic, dynamic);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                asset.name = name;
                AssetDatabase.CreateAsset(asset, path);
                asset.atlasTextures[0].name = name + " Atlas";
                asset.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                changes.Add(name + " made");
            }
            if (characters.Length > 0 && !asset.HasCharacters(characters, out List<char> _))
            {
                if (asset.atlasPopulationMode == AtlasPopulationMode.Static)
                {
                    asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                }
                asset.TryAddCharacters(characters, out string missing);
                if (!string.IsNullOrEmpty(missing))
                {
                    throw new InvalidOperationException(asset.name + " has no glyph for: " + missing);
                }
                changes.Add(asset.name + " characters");
            }
            AtlasPopulationMode wanted = keepStatic ? AtlasPopulationMode.Static : AtlasPopulationMode.Dynamic;
            if (asset.atlasPopulationMode != wanted)
            {
                asset.atlasPopulationMode = wanted; // static: only the atlas goes into the app, not the font file
                changes.Add(asset.name + " " + wanted);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static UiTheme Theme(TMP_FontAsset heading, TMP_FontAsset body, TMP_FontAsset icon, List<string> changes)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
                changes.Add("UiTheme made");
            }
            var so = new SerializedObject(theme);
            bool changed = SetRef(so, "_headingFont", heading) | SetRef(so, "_bodyFont", body) | SetRef(so, "_iconFont", icon);
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changes.Add("UiTheme fonts");
            }
            return theme;
        }

        internal static bool SetRef(SerializedObject so, string field, UnityEngine.Object value)
        {
            SerializedProperty p = so.FindProperty(field) ?? throw new InvalidOperationException("no field " + field);
            if (p.objectReferenceValue == value)
            {
                return false;
            }
            p.objectReferenceValue = value;
            return true;
        }

        // ------------------------------------------------------------------ top bar

        private static bool DressTopBar(Transform bar, UiTheme theme, List<string> changes)
        {
            if (bar == null)
            {
                throw new InvalidOperationException("TopBar is missing");
            }
            bool changed = Image(bar, theme, UiColorRole.Panel);
            changed |= AccentLine(bar, false, theme);
            foreach ((string name, UiIcon icon, UiColorRole color) in TopBarIcons)
            {
                Transform value = bar.Find(name);
                changed |= Text(value, theme, TextRole.Number, color == UiColorRole.TextMuted ? UiColorRole.Text : color);
                string iconName = name.Replace("Text", "Icon");
                if (bar.Find(iconName) == null)
                {
                    var go = new GameObject(iconName, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement), typeof(ThemedIcon));
                    go.layer = bar.gameObject.layer;
                    go.transform.SetParent(bar, false);
                    go.transform.SetSiblingIndex(value.GetSiblingIndex());
                    var layout = go.GetComponent<LayoutElement>();
                    layout.preferredWidth = TopBarIconWidth;
                    layout.minWidth = TopBarIconWidth;
                    go.GetComponent<ThemedIcon>().Set(theme, icon, color);
                    changed = true;
                    changes.Add("TopBar " + iconName);
                }
                else
                {
                    changed |= Icon(bar.Find(iconName), theme, icon, color);
                }
            }
            changed |= TodayField(bar, theme, changes);
            Transform spacer = bar.Find("Spacer");
            var spacerLayout = spacer != null ? spacer.GetComponent<LayoutElement>() : null;
            // the icons and today's gold take their room from the gap in the middle
            float spacerWidth = 512f - TopBarIconWidth * (TopBarIcons.Length + 1) - TodayTextWidth;
            if (spacerLayout != null && !Mathf.Approximately(spacerLayout.preferredWidth, spacerWidth))
            {
                spacerLayout.preferredWidth = spacerWidth;
                EditorUtility.SetDirty(spacerLayout);
                changed = true;
            }

            var hud = bar.GetComponentInParent<HudController>(true);
            if (hud != null)
            {
                var so = new SerializedObject(hud);
                bool set = SetRef(so, "_theme", theme);
                set |= SetRef(so, "_todayText", bar.Find("TodayText").GetComponent<TMP_Text>());
                if (set)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                    changes.Add("HudController theme");
                }
            }
            Transform speeds = bar.Find("SpeedButtons");
            foreach (Transform b in speeds)
            {
                Transform label = b.Find("Label");
                if (b.name == "PauseButton")
                {
                    changed |= Icon(label, theme, UiIcon.Pause, UiColorRole.Text);
                }
                else
                {
                    changed |= Text(label, theme, TextRole.ButtonLabel, UiColorRole.Text);
                }
            }
            if (changed)
            {
                changes.Add("TopBar");
            }
            return changed;
        }

        /// <summary>
        /// STEP 131 (screen shapes): the HUD canvas fits the width on screens narrower than 16:9 (<see cref="CanvasAspectMatch"/>,
        /// so the speed buttons stay on a 4:3 tablet) and today's gold keeps <see cref="TodayTextMinWidth"/> (readable at 16:9).
        /// Returns true when something was changed; running it again changes nothing.
        /// </summary>
        public static bool FitNarrowScreens(Transform safe, List<string> changes)
        {
            bool changed = false;
            CanvasScaler scaler = safe.GetComponentInParent<CanvasScaler>(true)
                ?? throw new InvalidOperationException("the HUD has no CanvasScaler");
            if (scaler.GetComponent<CanvasAspectMatch>() == null)
            {
                scaler.gameObject.AddComponent<CanvasAspectMatch>();
                changed = true;
                changes.Add("HUD CanvasAspectMatch");
            }
            Transform today = safe.Find("TopBar/TodayText");
            var layout = today != null ? today.GetComponent<LayoutElement>() : null;
            if (layout != null && !Mathf.Approximately(layout.minWidth, TodayTextMinWidth))
            {
                layout.minWidth = TodayTextMinWidth;
                EditorUtility.SetDirty(layout);
                changed = true;
                changes.Add("TopBar TodayText min width");
            }
            return changed;
        }

        /// <summary>Today's gold (STEP 121): a factory icon and "+12.30 g today" right after the gold total.</summary>
        private static bool TodayField(Transform bar, UiTheme theme, List<string> changes)
        {
            bool changed = false;
            Transform gold = bar.Find("GoldText");
            Transform today = bar.Find("TodayText");
            if (today == null)
            {
                GameObject copy = UnityEngine.Object.Instantiate(gold.gameObject, bar);
                copy.name = "TodayText";
                copy.transform.SetSiblingIndex(gold.GetSiblingIndex() + 1);
                copy.GetComponent<TMP_Text>().text = "-";
                var layout = copy.GetComponent<LayoutElement>();
                layout.preferredWidth = TodayTextWidth;
                layout.minWidth = 0f;
                today = copy.transform;
                changed = true;
                changes.Add("TopBar TodayText");
            }
            changed |= Text(today, theme, TextRole.Number, UiColorRole.TextMuted);
            if (bar.Find("TodayIcon") == null)
            {
                var go = new GameObject("TodayIcon", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement), typeof(ThemedIcon));
                go.layer = bar.gameObject.layer;
                go.transform.SetParent(bar, false);
                go.transform.SetSiblingIndex(today.GetSiblingIndex());
                var layout = go.GetComponent<LayoutElement>();
                layout.preferredWidth = TopBarIconWidth;
                layout.minWidth = TopBarIconWidth;
                go.GetComponent<ThemedIcon>().Set(theme, UiIcon.Factory, UiColorRole.TextMuted);
                changed = true;
                changes.Add("TopBar TodayIcon");
            }
            return changed;
        }

        // ------------------------------------------------------------------ menu buttons and notices (STEP 121)

        private static bool DressMenuButtons(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = false;
            foreach ((string name, UiIcon icon) in MenuButtons)
            {
                Transform button = safe.Find(name) ?? throw new InvalidOperationException(name + " is missing");
                changed |= Button(button, theme, ButtonRole.Secondary);
                if (button.Find("Icon") == null)
                {
                    var go = new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ThemedIcon));
                    go.layer = button.gameObject.layer;
                    go.transform.SetParent(button, false);
                    var rt = (RectTransform)go.transform;
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.sizeDelta = new Vector2(MenuIconWidth, 0f);
                    rt.anchoredPosition = new Vector2(16f, 0f);
                    go.GetComponent<ThemedIcon>().Set(theme, icon, UiColorRole.Text);
                    var label = (RectTransform)button.Find("Label");
                    label.offsetMin = new Vector2(16f + MenuIconWidth, label.offsetMin.y); // the word moves right of the icon
                    EditorUtility.SetDirty(label);
                    changed = true;
                    changes.Add(name + " icon");
                }
            }
            return changed;
        }

        private static bool DressNoticesAndBanners(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = false;
            foreach (string name in Notices)
            {
                Transform notice = safe.Find(name) ?? throw new InvalidOperationException(name + " is missing");
                changed |= Image(notice, theme, UiColorRole.Panel);
                changed |= Text(notice.Find("Text"), theme, TextRole.Heading, UiColorRole.Text, false); // green / red stays the screen's choice
            }
            Transform raid = safe.Find("RaidBanner") ?? throw new InvalidOperationException("RaidBanner is missing");
            changed |= Image(raid, theme, UiColorRole.Danger);
            changed |= Text(raid.Find("HintText"), theme, TextRole.Heading, UiColorRole.Text);
            if (raid.Find("WarningIcon") == null)
            {
                var go = new GameObject("WarningIcon", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement), typeof(ThemedIcon));
                go.layer = raid.gameObject.layer;
                go.transform.SetParent(raid, false);
                go.transform.SetSiblingIndex(0);
                var layout = go.GetComponent<LayoutElement>();
                layout.preferredWidth = TopBarIconWidth;
                layout.minWidth = TopBarIconWidth;
                go.GetComponent<ThemedIcon>().Set(theme, UiIcon.Warning, UiColorRole.Text);
                changed = true;
                changes.Add("RaidBanner icon");
            }
            Transform move = safe.Find("GuardMoveBanner") ?? throw new InvalidOperationException("GuardMoveBanner is missing");
            changed |= Image(move, theme, UiColorRole.Panel);
            changed |= Text(move.Find("HintText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= Button(move.Find("CancelButton"), theme, ButtonRole.Secondary);
            if (changed)
            {
                changes.Add("notices and banners");
            }
            return changed;
        }

        // ------------------------------------------------------------------ fuel tank window

        private static bool DressFuelTankPanel(Transform safe, UiTheme theme, List<string> changes)
        {
            Transform panel = safe.Find("FuelTankPanel") ?? throw new InvalidOperationException("FuelTankPanel is missing");
            bool changed = Image(panel, theme, UiColorRole.Panel);
            changed |= AccentLine(panel, true, theme);
            changed |= Text(panel.Find("Header/TitleText"), theme, TextRole.Title, UiColorRole.Text);
            changed |= Button(panel.Find("Header/CloseButton"), theme, ButtonRole.Close);
            changed |= Text(panel.Find("StatusText"), theme, TextRole.Body, UiColorRole.TextMuted);
            foreach (string row in new[] { "StockRow", "PriceRow", "UpgradeLevelRow" })
            {
                foreach (Transform t in panel.Find(row))
                {
                    changed |= Text(t, theme, t.name == "Label" ? TextRole.Body : TextRole.Number, t.name == "Label" ? UiColorRole.TextMuted : UiColorRole.Text);
                }
            }
            changed |= Button(panel.Find("BuyRow/BuyButton"), theme, ButtonRole.Primary);
            changed |= Button(panel.Find("UpgradeRow/UpgradeButton"), theme, ButtonRole.Primary);

            if (panel.GetComponent<UiPanelTransition>() == null)
            {
                if (panel.GetComponent<CanvasGroup>() == null)
                {
                    panel.gameObject.AddComponent<CanvasGroup>();
                }
                panel.gameObject.AddComponent<UiPanelTransition>();
                changed = true;
            }
            var transition = panel.GetComponent<UiPanelTransition>();
            if (transition.Theme != theme)
            {
                transition.Set(theme);
                EditorUtility.SetDirty(transition);
                changed = true;
            }
            var window = safe.GetComponentInParent<Canvas>(true).GetComponentInChildren<FuelTankPanel>(true)
                ?? UnityEngine.Object.FindAnyObjectByType<FuelTankPanel>(FindObjectsInactive.Include);
            var so = new SerializedObject(window);
            if (SetRef(so, "_transition", transition))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            if (changed)
            {
                changes.Add("FuelTankPanel");
            }
            return changed;
        }

        /// <summary>Texts whose font no longer matches the theme (a font asset was made again) take it again.</summary>
        private static bool Reapply(Transform root, UiTheme theme, List<string> changes)
        {
            bool changed = false;
            foreach (ThemedText part in root.GetComponentsInChildren<ThemedText>(true))
            {
                if (part.Theme == theme && part.GetComponent<TMP_Text>().font != theme.FontOf(part.Role))
                {
                    part.Apply();
                    Dirty(part);
                    changed = true;
                    changes.Add(part.name + " font");
                }
            }
            return changed;
        }

        // ------------------------------------------------------------------ parts

        internal static bool Text(Transform t, UiTheme theme, TextRole role, UiColorRole color, bool setColor = true)
        {
            if (t == null || t.GetComponent<TMP_Text>() == null)
            {
                throw new InvalidOperationException("text missing: " + (t == null ? "?" : t.name));
            }
            var part = t.GetComponent<ThemedText>() ?? t.gameObject.AddComponent<ThemedText>();
            if (part.Theme == theme && part.Role == role && part.ColorRole == color && part.SetsColor == setColor)
            {
                return false;
            }
            part.Set(theme, role, color, setColor);
            Dirty(part);
            return true;
        }

        internal static bool Icon(Transform t, UiTheme theme, UiIcon icon, UiColorRole color)
        {
            var part = t.GetComponent<ThemedIcon>() ?? t.gameObject.AddComponent<ThemedIcon>();
            if (part.Theme == theme && part.Icon == icon)
            {
                return false;
            }
            part.Set(theme, icon, color);
            Dirty(part);
            return true;
        }

        internal static bool Image(Transform t, UiTheme theme, UiColorRole color)
        {
            var part = t.GetComponent<ThemedImage>() ?? t.gameObject.AddComponent<ThemedImage>();
            if (part.Theme == theme && part.ColorRole == color)
            {
                return false;
            }
            part.Set(theme, color);
            Dirty(part);
            return true;
        }

        internal static bool Button(Transform t, UiTheme theme, ButtonRole role)
        {
            if (t == null)
            {
                throw new InvalidOperationException("button missing");
            }
            var part = t.GetComponent<ThemedButton>() ?? t.gameObject.AddComponent<ThemedButton>();
            if (part.Theme == theme && part.Role == role)
            {
                return false;
            }
            part.Set(theme, role);
            Dirty(part);
            return true;
        }

        /// <summary>A thin yellow line along the top (windows) or bottom (top bar) edge, outside the layout.</summary>
        internal static bool AccentLine(Transform parent, bool top, UiTheme theme)
        {
            if (parent.Find(AccentLineName) != null)
            {
                return false;
            }
            var go = new GameObject(AccentLineName, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ThemedImage));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            go.GetComponent<Image>().raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rt.sizeDelta = new Vector2(0f, AccentLineHeight);
            rt.anchoredPosition = Vector2.zero;
            go.GetComponent<ThemedImage>().Set(theme, UiColorRole.Accent);
            return true;
        }

        internal static void Dirty(Component c)
        {
            EditorUtility.SetDirty(c);
            foreach (Component other in c.GetComponents<Component>())
            {
                EditorUtility.SetDirty(other);
            }
        }
    }
}
