using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 126-B Korean: puts a <see cref="LocalizedText"/> on every fixed text in TestMine that the Korean table translates (a text the
    /// code writes — one a component points at, or a button label the code changes — is left to the code), and adds the "Language" button
    /// left of the Tutorial button in the Stats window. <see cref="FixedTexts"/> lists the fixed texts, for writing the table. Running it
    /// again changes nothing. (한국어 준비: 장면 고정 글자에 번역 붙이기·통계 창 언어 버튼)
    /// </summary>
    public static class LocalizationSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Localization";
        public const string ButtonName = "LanguageButton";
        public const string KoreanTableFile = "Assets/_Game/UI/Localization/Resources/Localization/ko.txt";

        /// <summary>The letters the Korean font keeps: ASCII, a few signs and the 2,350 common Hangul syllables (KS X 1001).</summary>
        public const string FontCharactersFile = "Assets/_Game/Art/Fonts/NotoSansKR-Characters.txt";
        public const int FontPointSize = 36;
        public const int FontPadding = 4;
        public const int FontAtlasSize = 2048;

        // components whose button labels the code writes at run time
        // components that write the labels of these buttons themselves (no field list = every button they hold)
        private static readonly Dictionary<string, string[]> LabelWriters = new Dictionary<string, string[]>
        {
            { "BuildPreviewController", new[] { "_buildButton" } },
            { "HudController", new[] { "_pauseButton", "_speedButtons" } },
            { "CrusherPanel", null },
            { "DevSaveButtons", null },
        };

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log("[Localization] Set Up Localization: " + (changes.Count == 0 ? "nothing to change" : string.Join(", ", changes)));
        }

        public static Dictionary<string, string> KoreanTable()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(KoreanTableFile) ?? throw new InvalidOperationException(KoreanTableFile + " is missing");
            return Loc.Parse(asset.text, null);
        }

        /// <summary>Makes or updates the setup (TestMine must be open; run Set Up Tutorial first); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = OpenScene();
            var changes = new List<string>();
            Dictionary<string, string> table = KoreanTable();
            bool changed = false;
            int added = 0;
            foreach (TMP_Text text in Fixed(scene))
            {
                var part = text.GetComponent<LocalizedText>();
                string english = part != null ? part.English : text.text;
                if (!table.ContainsKey(english))
                {
                    if (part != null)
                    {
                        // no longer in the table (for example a development button): back to the English text
                        text.text = part.English;
                        UnityEngine.Object.DestroyImmediate(part, true);
                        changes.Add("untranslated: " + english);
                        changed = true;
                    }
                    continue;
                }
                if (part == null)
                {
                    part = text.gameObject.AddComponent<LocalizedText>();
                    added++;
                }
                if (part.English != english)
                {
                    part.Set(english);
                    EditorUtility.SetDirty(part);
                    changed = true;
                }
            }
            if (added > 0)
            {
                changes.Add(added + " fixed texts translated");
                changed = true;
            }
            changed |= LanguageButton(scene, changes);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        public static string FontCharacters()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(FontCharactersFile) ?? throw new InvalidOperationException(FontCharactersFile + " is missing");
            return asset.text.TrimEnd('\n', '\r');
        }

        /// <summary>
        /// KI-039 (developer decision): the Korean font (also the body font) keeps only <see cref="FontCharacters"/>, drawn once in the editor
        /// (static), so the app carries the letter pictures and not the 10 MB font file. Same asset, so every text keeps pointing at it.
        /// </summary>
        public static List<string> KoreanFont()
        {
            var changes = new List<string>();
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiThemeSetup.BodyFontPath) ?? throw new InvalidOperationException("Run Set Up UI Theme first");
            string characters = FontCharacters();
            if (asset.atlasPopulationMode == AtlasPopulationMode.Static && Mathf.RoundToInt(asset.faceInfo.pointSize) == FontPointSize
                && asset.atlasPadding == FontPadding && asset.HasCharacters(characters, out List<char> _))
            {
                return changes;
            }
            var so = new SerializedObject(asset);
            so.FindProperty("m_AtlasWidth").intValue = FontAtlasSize;
            so.FindProperty("m_AtlasHeight").intValue = FontAtlasSize;
            so.FindProperty("m_AtlasPadding").intValue = FontPadding;
            so.FindProperty("m_FaceInfo.m_PointSize").floatValue = FontPointSize;
            so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            so.FindProperty("m_IsMultiAtlasTexturesEnabled").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic; // the font file is needed while drawing
            asset.ClearFontAssetData(true);
            asset.TryAddCharacters(characters, out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                throw new InvalidOperationException("Noto Sans KR has no glyph for: " + missing);
            }
            asset.material.SetFloat(ShaderUtilities.ID_GradientScale, FontPadding + 1);
            asset.atlasPopulationMode = AtlasPopulationMode.Static; // only the letter pictures go into the app
            EditorUtility.SetDirty(asset);
            EditorUtility.SetDirty(asset.material);
            AssetDatabase.SaveAssets();
            changes.Add("Noto Sans KR static: " + characters.Length + " letters on " + asset.atlasTextures.Length + " atlas(es) of " + FontAtlasSize);
            return changes;
        }

        /// <summary>The English fixed texts of the scene, each once (for writing the table).</summary>
        public static List<string> FixedTexts()
        {
            return Fixed(OpenScene()).Select(t => t.GetComponent<LocalizedText>() != null ? t.GetComponent<LocalizedText>().English : t.text)
                .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList();
        }

        private static Scene OpenScene()
        {
            Scene scene = SceneManager.GetSceneByPath(SiteModelSetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + SiteModelSetup.ScenePath + " first.");
            }
            return scene;
        }

        /// <summary>The texts no code writes: not pointed at by a component, not a code-written button label, not an icon.</summary>
        public static List<TMP_Text> Fixed(Scene scene)
        {
            var written = new HashSet<TMP_Text>();
            var writtenButtons = new HashSet<Button>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null || behaviour is LocalizedText || behaviour is ThemedText || behaviour is ThemedIcon || behaviour is ThemedButton)
                    {
                        continue;
                    }
                    bool labels = LabelWriters.TryGetValue(behaviour.GetType().Name, out string[] buttonFields);
                    SerializedProperty p = new SerializedObject(behaviour).GetIterator();
                    while (p.Next(true))
                    {
                        if (p.propertyType != SerializedPropertyType.ObjectReference)
                        {
                            continue;
                        }
                        if (p.objectReferenceValue is TMP_Text text)
                        {
                            written.Add(text);
                        }
                        else if (labels && p.objectReferenceValue is Button button
                            && (buttonFields == null || buttonFields.Any(f => p.propertyPath == f || p.propertyPath.StartsWith(f + ".Array", StringComparison.Ordinal))))
                        {
                            writtenButtons.Add(button);
                        }
                    }
                }
            }
            var result = new List<TMP_Text>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (written.Contains(text) || text.GetComponent<ThemedIcon>() != null)
                    {
                        continue;
                    }
                    Button owner = text.GetComponentInParent<Button>(true);
                    if (owner != null && writtenButtons.Contains(owner))
                    {
                        continue;
                    }
                    result.Add(text);
                }
            }
            return result;
        }

        // a copy of the Effects button, left of the Tutorial button
        private static bool LanguageButton(Scene scene, List<string> changes)
        {
            Transform safe = scene.GetRootGameObjects().Select(r => r.transform.Find("SafeArea")).FirstOrDefault(t => t != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath) ?? throw new InvalidOperationException("Run Set Up UI Theme first");
            Transform panel = WorkerUiSetup.Find(safe, "StatsPanel");
            Transform effects = panel.Find(EffectsSetup.ButtonName) ?? throw new InvalidOperationException("Run Set Up Effects first");
            var stats = UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include) ?? throw new InvalidOperationException("StatsPanel is missing");
            bool changed = false;
            Transform button = panel.Find(ButtonName);
            if (button == null)
            {
                button = UnityEngine.Object.Instantiate(effects.gameObject, panel).transform;
                button.name = ButtonName;
                button.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
                changed = true;
            }
            var rt = (RectTransform)button;
            var anchor = new Vector2(1f, 0f);
            var position = new Vector2(-32f - 4f * (EffectsSetup.ButtonWidth + AudioSetup.Gap), 24f);
            var size = new Vector2(EffectsSetup.ButtonWidth, EffectsSetup.ButtonHeight);
            if (rt.anchorMin != anchor || rt.anchorMax != anchor || rt.pivot != anchor || rt.anchoredPosition != position || rt.sizeDelta != size)
            {
                rt.anchorMin = anchor;
                rt.anchorMax = anchor;
                rt.pivot = anchor;
                rt.anchoredPosition = position;
                rt.sizeDelta = size;
                EditorUtility.SetDirty(rt);
                changed = true;
            }
            changed |= UiThemeSetup.Button(button, theme, ButtonRole.Secondary);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            string text = LanguageSettings.Label(GameLanguage.English);
            if (label.text != text)
            {
                label.text = text;
                EditorUtility.SetDirty(label);
                changed = true;
            }
            var so = new SerializedObject(stats);
            changed |= UiThemeSetup.SetRef(so, "_languageButton", button.GetComponent<Button>());
            changed |= UiThemeSetup.SetRef(so, "_languageText", label);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Language button in the Stats window");
            }
            return changed;
        }
    }
}
