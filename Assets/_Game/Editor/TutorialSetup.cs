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
    /// STEP 126-A tutorial: puts a "Tutorial" object under HUD/SafeArea (above the menu buttons, below the windows) with the guide box
    /// (top left, under the top bar: "1 / 8", the step text and a close button) and the glowing frame for the menu buttons, a
    /// <see cref="TutorialGuide"/> wired to them, and a "Tutorial: On" button left of the Music button in the Stats window. Nothing in it
    /// blocks a touch but the close button. Running it again changes nothing. (튜토리얼 준비: 안내 상자·반짝이는 틀·통계 창 버튼)
    /// </summary>
    public static class TutorialSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Tutorial";
        public const string RootName = "Tutorial";
        public const string BoxName = "TutorialBox";
        public const string HighlightName = "TutorialHighlight";
        public const string ButtonName = "TutorialButton";
        public static readonly Vector2 BoxPosition = new Vector2(24f, -126f);
        public static readonly Vector2 BoxSize = new Vector2(900f, 160f);
        public const float FrameThickness = 6f;

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log("[Tutorial] Set Up Tutorial: " + (changes.Count == 0 ? "nothing to change" : string.Join(", ", changes)));
        }

        /// <summary>Makes or updates the tutorial setup (TestMine must be open; run Set Up Audio first); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(SiteModelSetup.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + SiteModelSetup.ScenePath + " first.");
            }
            var changes = new List<string>();
            Transform safe = scene.GetRootGameObjects().Select(r => r.transform.Find("SafeArea")).FirstOrDefault(t => t != null)
                ?? throw new InvalidOperationException("HUD/SafeArea is missing");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeSetup.ThemePath)
                ?? throw new InvalidOperationException("Run Set Up UI Theme first");

            bool changed = false;
            Transform root = safe.Find(RootName);
            if (root == null)
            {
                var go = new GameObject(RootName, typeof(RectTransform));
                go.layer = safe.gameObject.layer;
                go.transform.SetParent(safe, false);
                root = go.transform;
                changes.Add("Tutorial object");
                changed = true;
            }
            changed |= Stretch((RectTransform)root);
            // above the menu buttons (the frame is drawn over them), below every window
            int below = WorkerUiSetup.Find(safe, "HirePanel").GetSiblingIndex();
            if (root.GetSiblingIndex() != below - 1)
            {
                root.SetSiblingIndex(root.GetSiblingIndex() < below ? below - 1 : below);
                changed = true;
            }

            Transform highlight = Highlight(root, theme, ref changed, changes);
            Transform box = Box(root, safe, theme, ref changed, changes);

            var guide = root.GetComponent<TutorialGuide>();
            if (guide == null)
            {
                guide = root.gameObject.AddComponent<TutorialGuide>();
                changed = true;
            }
            var so = new SerializedObject(guide);
            bool refs = UiThemeSetup.SetRef(so, "_box", box.gameObject);
            refs |= UiThemeSetup.SetRef(so, "_counterText", box.Find("CounterText").GetComponent<TMP_Text>());
            refs |= UiThemeSetup.SetRef(so, "_stepText", box.Find("StepText").GetComponent<TMP_Text>());
            refs |= UiThemeSetup.SetRef(so, "_closeButton", box.Find("CloseButton").GetComponent<Button>());
            refs |= UiThemeSetup.SetRef(so, "_highlight", highlight);
            refs |= UiThemeSetup.SetRef(so, "_highlightGroup", highlight.GetComponent<CanvasGroup>());
            refs |= UiThemeSetup.SetRef(so, "_hireButton", WorkerUiSetup.Find(safe, "HireButton"));
            refs |= UiThemeSetup.SetRef(so, "_shopButton", WorkerUiSetup.Find(safe, "ShopButton"));
            refs |= UiThemeSetup.SetRef(so, "_buildButton", WorkerUiSetup.Find(safe, "BuildButton"));
            refs |= Windows(so, safe);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (refs)
            {
                changes.Add("TutorialGuide wiring");
                changed = true;
            }
            changed |= StatsButton(safe, theme, changes);

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        public static readonly string[] WindowNames = { "HirePanel", "CrewPanel", "ShopPanel", "BuildPanel", "StatsPanel" };

        private static bool Windows(SerializedObject so, Transform safe)
        {
            SerializedProperty list = so.FindProperty("_windows");
            bool changed = list.arraySize != WindowNames.Length;
            list.arraySize = WindowNames.Length;
            for (int i = 0; i < WindowNames.Length; i++)
            {
                GameObject window = WorkerUiSetup.Find(safe, WindowNames[i]).gameObject;
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                if (item.objectReferenceValue != window)
                {
                    item.objectReferenceValue = window;
                    changed = true;
                }
            }
            return changed;
        }

        private static bool Stretch(RectTransform rt)
        {
            if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.offsetMin == Vector2.zero && rt.offsetMax == Vector2.zero)
            {
                return false;
            }
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            EditorUtility.SetDirty(rt);
            return true;
        }

        // four yellow bars around a menu button; a CanvasGroup makes it glow and lets every touch through
        private static Transform Highlight(Transform root, UiTheme theme, ref bool changed, List<string> changes)
        {
            Transform t = root.Find(HighlightName);
            if (t == null)
            {
                var go = new GameObject(HighlightName, typeof(RectTransform), typeof(CanvasGroup));
                go.layer = root.gameObject.layer;
                go.transform.SetParent(root, false);
                var group = go.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
                rt.sizeDelta = new Vector2(236f, 126f);
                string[] names = { "Top", "Bottom", "Left", "Right" };
                for (int i = 0; i < 4; i++)
                {
                    var bar = new GameObject(names[i], typeof(RectTransform), typeof(Image), typeof(ThemedImage));
                    bar.layer = go.layer;
                    bar.transform.SetParent(go.transform, false);
                    bar.GetComponent<Image>().raycastTarget = false;
                    var b = (RectTransform)bar.transform;
                    bool horizontal = i < 2;
                    float edge = i == 1 || i == 2 ? 0f : 1f;
                    b.anchorMin = horizontal ? new Vector2(0f, edge) : new Vector2(edge, 0f);
                    b.anchorMax = horizontal ? new Vector2(1f, edge) : new Vector2(edge, 1f);
                    b.pivot = horizontal ? new Vector2(0.5f, edge) : new Vector2(edge, 0.5f);
                    b.sizeDelta = horizontal ? new Vector2(0f, FrameThickness) : new Vector2(FrameThickness, 0f);
                    b.anchoredPosition = Vector2.zero;
                    bar.GetComponent<ThemedImage>().Set(theme, UiColorRole.Accent);
                }
                go.SetActive(false);
                t = go.transform;
                changes.Add("glowing frame");
                changed = true;
            }
            if (t.GetSiblingIndex() != 0)
            {
                t.SetSiblingIndex(0);
                changed = true;
            }
            return t;
        }

        private static Transform Box(Transform root, Transform safe, UiTheme theme, ref bool changed, List<string> changes)
        {
            Transform t = root.Find(BoxName);
            if (t == null)
            {
                var go = new GameObject(BoxName, typeof(RectTransform), typeof(Image), typeof(ThemedImage));
                go.layer = root.gameObject.layer;
                go.transform.SetParent(root, false);
                go.GetComponent<Image>().raycastTarget = false;
                t = go.transform;

                TMP_Text counter = NewText(t, "CounterText", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(160f, 48f));
                counter.alignment = TextAlignmentOptions.MidlineLeft;
                TMP_Text step = NewText(t, "StepText", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var srt = (RectTransform)step.transform;
                srt.offsetMin = new Vector2(24f, 12f);
                srt.offsetMax = new Vector2(-112f, -62f);
                step.alignment = TextAlignmentOptions.TopLeft;
                step.textWrappingMode = TextWrappingModes.Normal;
                step.enableAutoSizing = true;

                Transform source = WorkerUiSetup.Find(safe, "StatsPanel/CloseButton");
                var close = UnityEngine.Object.Instantiate(source.gameObject, t).transform;
                close.name = "CloseButton";
                close.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
                var crt = (RectTransform)close;
                crt.anchorMin = Vector2.one;
                crt.anchorMax = Vector2.one;
                crt.pivot = Vector2.one;
                crt.anchoredPosition = new Vector2(-10f, -10f);
                crt.sizeDelta = new Vector2(88f, 88f);
                go.SetActive(false);
                changes.Add("guide box");
                changed = true;
            }
            var rt = (RectTransform)t;
            var corner = new Vector2(0f, 1f);
            if (rt.anchorMin != corner || rt.anchorMax != corner || rt.pivot != corner || rt.anchoredPosition != BoxPosition || rt.sizeDelta != BoxSize)
            {
                rt.anchorMin = corner;
                rt.anchorMax = corner;
                rt.pivot = corner;
                rt.anchoredPosition = BoxPosition;
                rt.sizeDelta = BoxSize;
                EditorUtility.SetDirty(rt);
                changed = true;
            }
            changed |= UiThemeSetup.Image(t, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(t, true, theme);
            changed |= UiThemeSetup.Text(t.Find("CounterText"), theme, TextRole.Heading, UiColorRole.Accent);
            changed |= UiThemeSetup.Text(t.Find("StepText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Button(t.Find("CloseButton"), theme, ButtonRole.Close);
            return t;
        }

        private static TMP_Text NewText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            return text;
        }

        // a copy of the Effects button, left of the Music button
        private static bool StatsButton(Transform safe, UiTheme theme, List<string> changes)
        {
            Transform panel = WorkerUiSetup.Find(safe, "StatsPanel");
            Transform effects = panel.Find(EffectsSetup.ButtonName) ?? throw new InvalidOperationException("Run Set Up Effects first");
            var stats = UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("StatsPanel is missing");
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
            var position = new Vector2(-32f - 3f * (EffectsSetup.ButtonWidth + AudioSetup.Gap), 24f);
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
            string text = TutorialRules.ButtonLabel(0, false);
            if (label.text != text)
            {
                label.text = text;
                EditorUtility.SetDirty(label);
                changed = true;
            }
            var so = new SerializedObject(stats);
            changed |= UiThemeSetup.SetRef(so, "_tutorialButton", button.GetComponent<Button>());
            changed |= UiThemeSetup.SetRef(so, "_tutorialText", label);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (changed)
            {
                changes.Add("Tutorial button in the Stats window");
            }
            return changed;
        }
    }
}
