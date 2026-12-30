using System;
using System.Collections.Generic;
using GoldMineFrontier.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 122-A: puts the shared look (UI_GUIDE.md) on the worker windows — hiring (cards, Hire button), the crew list (small stat
    /// bars and a fatigue bar on every line, the sort buttons above the list), the worker details (experience and fatigue bars, red
    /// Fire) with its confirm window, and the miner picker (value and fatigue bars). Only the look and layout change; called by
    /// <see cref="UiThemeSetup.Run"/>. Running it again changes nothing.
    /// (광부 화면들의 모습: 채용 카드, Crew 목록 막대·정렬 버튼, 상세 경험치·피로도 막대, 광부 선택 창 막대)
    /// </summary>
    internal static class WorkerUiSetup
    {
        public const float CrewRowHeight = 148f;
        public const float CrewRowGap = 12f;
        public const float SortBarTop = 110f;
        public const float SortButtonWidth = 240f;
        public const float SmallBarHeight = 8f;

        /// <summary>Sort buttons above the crew list, left to right (field on <see cref="CrewPanel"/>, label).</summary>
        public static readonly (string Name, string Field, string Label)[] SortButtons =
        {
            ("SortMiningButton", "_sortMining", CrewFormat.SortMining),
            ("SortWageButton", "_sortWage", CrewFormat.SortWage),
            ("SortFatigueButton", "_sortFatigue", CrewFormat.SortFatigue)
        };

        private static readonly string[] StatRows = { "STRRow", "ENDRow", "SKLRow", "TECRow" };

        /// <summary>The developer buttons at the bottom; the theme window is slightly see-through, so they hide while a big window is open.</summary>
        public static readonly string[] DevButtons = { "DevGridButton", "DevLoadButton", "DevSaveStatus", "DevSaveButton", "DevNewGameButton" };

        public static bool Dress(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = DressHire(Find(safe, "HirePanel"), theme);
            changed |= DressCrew(Find(safe, "CrewPanel"), theme);
            changed |= HideDevButtons(UnityEngine.Object.FindAnyObjectByType<HirePanel>(FindObjectsInactive.Include), safe);
            changed |= HideDevButtons(UnityEngine.Object.FindAnyObjectByType<CrewPanel>(FindObjectsInactive.Include), safe);
            changed |= DressPicker(Find(safe, "MinerPicker"), theme);
            if (changed)
            {
                changes.Add("worker windows");
            }
            return changed;
        }

        // ------------------------------------------------------------------ hiring

        private static bool DressHire(Transform panel, UiTheme theme)
        {
            bool changed = Window(panel, theme);
            changed |= UiThemeSetup.Text(Find(panel, "WorkerCountText"), theme, TextRole.Body, UiColorRole.Money);
            changed |= UiThemeSetup.Text(Find(panel, "NextListText"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(panel, "MessageText"), theme, TextRole.Body, UiColorRole.Gold);
            foreach (Transform card in Find(panel, "Cards"))
            {
                changed |= UiThemeSetup.Image(card, theme, UiColorRole.PanelHeader);
                Transform content = Find(card, "Content");
                changed |= Worker(content, theme);
                changed |= UiThemeSetup.Text(Find(content, "MiningText"), theme, TextRole.Body, UiColorRole.Text);
                changed |= UiThemeSetup.Text(Find(content, "SalaryText"), theme, TextRole.Number, UiColorRole.Money);
                changed |= UiThemeSetup.Text(Find(content, "SummaryText"), theme, TextRole.Small, UiColorRole.TextMuted);
                changed |= UiThemeSetup.Button(Find(content, "HireButton"), theme, ButtonRole.Primary);
                changed |= EmptyTexts(Find(card, "Empty"), theme);
            }
            return changed;
        }

        // ------------------------------------------------------------------ crew

        private static bool DressCrew(Transform panel, UiTheme theme)
        {
            bool changed = Window(panel, theme);
            changed |= UiThemeSetup.Text(Find(panel, "WorkerCountText"), theme, TextRole.Body, UiColorRole.Money);
            changed |= UiThemeSetup.Text(Find(panel, "NextPayText"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(panel, "PayrollText"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(panel, "MessageText"), theme, TextRole.Body, UiColorRole.Gold);
            changed |= UiThemeSetup.Text(Find(panel, "EmptyListText"), theme, TextRole.Body, UiColorRole.TextMuted);

            // the list gives the sort buttons room at its top; its bottom stays where it was
            Transform list = Find(panel, "List");
            var grid = list.GetComponent<GridLayoutGroup>();
            var cell = new Vector2(grid.cellSize.x, CrewRowHeight);
            if (grid.cellSize != cell || grid.spacing.y != CrewRowGap)
            {
                grid.cellSize = cell;
                grid.spacing = new Vector2(grid.spacing.x, CrewRowGap);
                EditorUtility.SetDirty(grid);
                changed = true;
            }
            float listHeight = 4 * CrewRowHeight + 3 * CrewRowGap;
            float bottom = 80f; // above the message line
            float panelHeight = ((RectTransform)panel).rect.height;
            float center = bottom + listHeight / 2f - panelHeight / 2f;
            changed |= Place(list, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(24f, center),
                new Vector2(-36f, listHeight - panelHeight));
            changed |= SortBar(panel, theme);

            foreach (Transform row in list)
            {
                changed |= CrewRow(row, theme);
            }

            Transform detail = Find(panel, "Detail");
            changed |= UiThemeSetup.Image(detail, theme, UiColorRole.PanelHeader);
            changed |= DetailView(detail, theme);
            changed |= EmptyTexts(Find(detail, "Empty"), theme);

            Transform box = Find(panel, "Confirm/Box");
            changed |= UiThemeSetup.Image(box, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(box, true, theme);
            changed |= UiThemeSetup.Text(Find(box, "ConfirmText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Button(Find(box, "YesButton"), theme, ButtonRole.Danger);
            changed |= UiThemeSetup.Button(Find(box, "NoButton"), theme, ButtonRole.Secondary);
            return changed;
        }

        private static bool SortBar(Transform panel, UiTheme theme)
        {
            bool changed = false;
            Transform bar = panel.Find("SortBar");
            if (bar == null)
            {
                var go = new GameObject("SortBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                go.layer = panel.gameObject.layer;
                go.transform.SetParent(panel, false);
                go.transform.SetSiblingIndex(Find(panel, "List").GetSiblingIndex());
                var layout = go.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = theme.Gap;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                bar = go.transform;
                changed = true;
            }
            changed |= Place(bar, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(24f, -SortBarTop),
                new Vector2(-36f, theme.MinTouchSize));

            Transform label = bar.Find("SortLabel");
            if (label == null)
            {
                label = NewText(bar, "SortLabel", CrewFormat.SortLabel).transform;
                var element = label.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = 100f;
                element.preferredHeight = theme.MinTouchSize;
                label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
                changed = true;
            }
            changed |= UiThemeSetup.Text(label, theme, TextRole.Body, UiColorRole.TextMuted);

            var crew = UnityEngine.Object.FindAnyObjectByType<CrewPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("CrewPanel component is missing");
            var so = new SerializedObject(crew);
            bool refs = false;
            foreach ((string name, string field, string text) in SortButtons)
            {
                Transform button = bar.Find(name);
                if (button == null)
                {
                    var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                    go.layer = bar.gameObject.layer;
                    go.transform.SetParent(bar, false);
                    go.GetComponent<Button>().targetGraphic = go.GetComponent<Image>();
                    var element = go.GetComponent<LayoutElement>();
                    element.preferredWidth = SortButtonWidth;
                    element.preferredHeight = theme.MinTouchSize;
                    GameObject labelGo = NewText(go.transform, "Label", text);
                    Stretch((RectTransform)labelGo.transform);
                    TMP_Text tmp = labelGo.GetComponent<TMP_Text>();
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.enableAutoSizing = true;
                    tmp.raycastTarget = false;
                    button = go.transform;
                    changed = true;
                }
                changed |= UiThemeSetup.Button(button, theme, ButtonRole.Secondary);
                refs |= UiThemeSetup.SetRef(so, field, button.GetComponent<Button>());
            }
            if (refs)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// A crew list line (548 × 148): name and what the miner does on top, type and mining below, then four small stat bars
        /// ("STR 62" over each) and the fatigue bar.
        /// </summary>
        private static bool CrewRow(Transform row, UiTheme theme)
        {
            const float left = 156f;
            const float right = 20f;
            const float side = 170f; // activity and mining at the right
            bool changed = false;
            Vector2 topLeft = new Vector2(0f, 1f);
            changed |= Place(Find(row, "NameText"), topLeft, new Vector2(1f, 1f), topLeft, new Vector2(left, -8f), new Vector2(-(left + right + side + 8f), 42f));
            changed |= Place(Find(row, "ActivityText"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-right, -8f), new Vector2(side, 42f));
            changed |= Place(Find(row, "TypeText"), topLeft, new Vector2(1f, 1f), topLeft, new Vector2(left, -52f), new Vector2(-(left + right + side + 8f), 30f));
            changed |= Place(Find(row, "MiningText"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-right, -52f), new Vector2(side, 30f));
            changed |= UiThemeSetup.Text(Find(row, "NameText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Text(Find(row, "ActivityText"), theme, TextRole.Small, UiColorRole.TextMuted, false);
            changed |= UiThemeSetup.Text(Find(row, "TypeText"), theme, TextRole.Small, UiColorRole.Text, false);
            changed |= UiThemeSetup.Text(Find(row, "MiningText"), theme, TextRole.Small, UiColorRole.TextMuted, false);
            changed |= Initials(Find(row, "Portrait/Initials"), theme);

            float width = 548f - left - right;
            float gap = 8f;
            float statWidth = (width - 3 * gap) / 4f;
            var bars = new UiBar[4];
            for (int i = 0; i < 4; i++)
            {
                string stat = CrewFormat.StatNames[i];
                float x = left + i * (statWidth + gap);
                TMP_Text text = Text(row, stat + "Text", CrewFormat.StatBarText(i, 0), new Vector2(x, -84f), new Vector2(statWidth, 20f), theme,
                    UiColorRole.TextMuted, ref changed);
                bars[i] = Bar(row, stat + "Bar", new Vector2(x, -106f), new Vector2(statWidth, SmallBarHeight), text, theme, ref changed);
            }
            TMP_Text fatigueText = Text(row, "FatigueText", CrewFormat.FatigueText(0), new Vector2(left, -116f), new Vector2(140f, 26f), theme,
                UiColorRole.TextMuted, ref changed);
            UiBar fatigue = Bar(row, "FatigueBar", new Vector2(left + 148f, -125f), new Vector2(width - 148f, SmallBarHeight), fatigueText, theme,
                ref changed);

            var view = row.GetComponent<CrewRowView>() ?? throw new InvalidOperationException(row.name + " has no CrewRowView");
            var so = new SerializedObject(view);
            bool refs = UiThemeSetup.SetRef(so, "_theme", theme) | SetArray(so, "_statBars", bars) | UiThemeSetup.SetRef(so, "_fatigueBar", fatigue);
            if (refs)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        private static bool DetailView(Transform detail, UiTheme theme)
        {
            Transform content = Find(detail, "Content");
            bool changed = Worker(content, theme);
            changed |= UiThemeSetup.Text(Find(content, "MiningText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(Find(content, "SalaryText"), theme, TextRole.Number, UiColorRole.Money);
            changed |= UiThemeSetup.Text(Find(content, "StatusText"), theme, TextRole.Body, UiColorRole.TextMuted, false);
            changed |= UiThemeSetup.Text(Find(content, "JobText"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(content, "ExperienceText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(Find(content, "FatigueText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(Find(content, "OwedText"), theme, TextRole.Body, UiColorRole.Danger);
            changed |= UiThemeSetup.Text(Find(content, "MinedText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Button(Find(content, "FireButton"), theme, ButtonRole.Danger);

            // XP and fatigue: the text on the left of the right half, its bar after it
            const float textWidth = 330f;
            const float barWidth = 200f;
            var half = new Vector2(0.5f, 1f);
            var bars = new UiBar[2];
            string[] names = { "Experience", "Fatigue" };
            float[] tops = { -400f, -446f };
            for (int i = 0; i < 2; i++)
            {
                Transform text = Find(content, names[i] + "Text");
                changed |= Place(text, half, half, new Vector2(0f, 1f), new Vector2(0f, tops[i]), new Vector2(textWidth, 46f));
                bars[i] = Bar(content, names[i] + "Bar", Vector2.zero, Vector2.zero, null, theme, ref changed);
                changed |= Place(bars[i].transform, half, half, new Vector2(0f, 0.5f), new Vector2(textWidth + 10f, tops[i] - 23f), new Vector2(barWidth, 16f));
            }
            var view = detail.GetComponent<WorkerDetailView>() ?? throw new InvalidOperationException("WorkerDetailView is missing");
            var so = new SerializedObject(view);
            if (UiThemeSetup.SetRef(so, "_experienceBar", bars[0]) | UiThemeSetup.SetRef(so, "_fatigueBar", bars[1]))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        // ------------------------------------------------------------------ miner picker

        private static bool DressPicker(Transform panel, UiTheme theme)
        {
            bool changed = Window(panel, theme);
            changed |= Place(Find(panel, "CloseButton"), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f),
                new Vector2(theme.MinTouchSize, theme.MinTouchSize));
            changed |= UiThemeSetup.Text(Find(panel, "EmptyText"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(panel, "ResultText"), theme, TextRole.Body, UiColorRole.Gold);
            foreach (Transform row in Find(panel, "List"))
            {
                changed |= PickRow(row, theme);
            }
            return changed;
        }

        /// <summary>A picker line (378 × 120): name, then the note, then the value and fatigue, each with a small bar under it.</summary>
        private static bool PickRow(Transform row, UiTheme theme)
        {
            const float left = 120f;
            const float right = 14f;
            float group = (378f - left - right - 12f) / 2f;
            var topLeft = new Vector2(0f, 1f);
            var topStretch = new Vector2(1f, 1f);
            bool changed = Place(Find(row, "NameText"), topLeft, topStretch, topLeft, new Vector2(left, -8f), new Vector2(-(left + right), 40f));
            changed |= Place(Find(row, "NoteText"), topLeft, topStretch, topLeft, new Vector2(left, -48f), new Vector2(-(left + right), 30f));
            changed |= Place(Find(row, "MiningText"), topLeft, topLeft, topLeft, new Vector2(left, -82f), new Vector2(group, 20f));
            changed |= UiThemeSetup.Text(Find(row, "NameText"), theme, TextRole.Heading, UiColorRole.Text, false);
            changed |= UiThemeSetup.Text(Find(row, "NoteText"), theme, TextRole.Small, UiColorRole.Text, false);
            changed |= UiThemeSetup.Text(Find(row, "MiningText"), theme, TextRole.Small, UiColorRole.TextMuted);
            TMP_Text mining = Find(row, "MiningText").GetComponent<TMP_Text>();
            if (mining.alignment != TextAlignmentOptions.MidlineLeft)
            {
                mining.alignment = TextAlignmentOptions.MidlineLeft;
                EditorUtility.SetDirty(mining);
                changed = true;
            }
            changed |= Initials(Find(row, "Portrait/Initials"), theme);
            UiBar value = Bar(row, "ValueBar", new Vector2(left, -104f), new Vector2(group, SmallBarHeight), null, theme, ref changed);
            float x = left + group + 12f;
            TMP_Text fatigueText = Text(row, "FatigueText", CrewFormat.FatigueText(0), new Vector2(x, -82f), new Vector2(group, 20f), theme,
                UiColorRole.TextMuted, ref changed);
            UiBar fatigue = Bar(row, "FatigueBar", new Vector2(x, -104f), new Vector2(group, SmallBarHeight), fatigueText, theme, ref changed);

            var view = row.GetComponent<MinerPickRowView>() ?? throw new InvalidOperationException(row.name + " has no MinerPickRowView");
            var so = new SerializedObject(view);
            if (UiThemeSetup.SetRef(so, "_theme", theme) | UiThemeSetup.SetRef(so, "_valueBar", value) | UiThemeSetup.SetRef(so, "_fatigueBar", fatigue))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        // ------------------------------------------------------------------ shared parts

        /// <summary>Adds the developer buttons to a window's "hidden while open" list (once).</summary>
        internal static bool HideDevButtons(Component window, Transform safe)
        {
            if (window == null)
            {
                throw new InvalidOperationException("window component is missing");
            }
            var so = new SerializedObject(window);
            SerializedProperty list = so.FindProperty("_hideWhileOpen") ?? throw new InvalidOperationException("no _hideWhileOpen");
            bool changed = false;
            foreach (string name in DevButtons)
            {
                GameObject dev = Find(safe, name).gameObject;
                bool present = false;
                for (int i = 0; i < list.arraySize && !present; i++)
                {
                    present = list.GetArrayElementAtIndex(i).objectReferenceValue == dev;
                }
                if (!present)
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = dev;
                    changed = true;
                }
            }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return changed;
        }

        /// <summary>Window background, top accent line, title and close button.</summary>
        internal static bool Window(Transform panel, UiTheme theme)
        {
            bool changed = UiThemeSetup.Image(panel, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(panel, true, theme);
            changed |= UiThemeSetup.Text(Find(panel, "TitleText"), theme, TextRole.Title, UiColorRole.Text);
            changed |= UiThemeSetup.Button(Find(panel, "CloseButton"), theme, ButtonRole.Close);
            return changed;
        }

        /// <summary>Name, type, initials and the four stat rows of a hiring card or the worker details.</summary>
        private static bool Worker(Transform content, UiTheme theme)
        {
            bool changed = UiThemeSetup.Text(Find(content, "NameText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Text(Find(content, "TypeText"), theme, TextRole.Body, UiColorRole.Text, false); // type colour from the code
            Transform initials = content.Find("Portrait/Initials");
            if (initials != null)
            {
                changed |= Initials(initials, theme);
            }
            foreach (string name in StatRows)
            {
                Transform row = Find(content, name);
                changed |= UiThemeSetup.Text(Find(row, "Label"), theme, TextRole.Small, UiColorRole.TextMuted);
                changed |= UiThemeSetup.Text(Find(row, "Value"), theme, TextRole.Number, UiColorRole.Text);
                changed |= UiThemeSetup.Image(Find(row, "Bar"), theme, UiColorRole.Secondary);
                changed |= UiThemeSetup.Image(Find(row, "Bar/Fill"), theme, UiColorRole.Accent);
            }
            return changed;
        }

        private static bool EmptyTexts(Transform empty, UiTheme theme)
        {
            bool changed = UiThemeSetup.Text(Find(empty, "EmptyTitle"), theme, TextRole.Heading, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(Find(empty, "EmptyHint"), theme, TextRole.Body, UiColorRole.TextMuted);
            return changed;
        }

        /// <summary>The letters on a placeholder portrait take the title font and keep their size.</summary>
        private static bool Initials(Transform t, UiTheme theme)
        {
            var text = t.GetComponent<TMP_Text>();
            if (text.font == theme.HeadingFont)
            {
                return false;
            }
            text.font = theme.HeadingFont;
            EditorUtility.SetDirty(text);
            return true;
        }

        private static TMP_Text Text(Transform parent, string name, string start, Vector2 position, Vector2 size, UiTheme theme,
            UiColorRole color, ref bool changed)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                GameObject go = NewText(parent, name, start);
                TMP_Text tmp = go.GetComponent<TMP_Text>();
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.enableAutoSizing = true;
                tmp.raycastTarget = false;
                t = go.transform;
                changed = true;
            }
            var topLeft = new Vector2(0f, 1f);
            changed |= Place(t, topLeft, topLeft, topLeft, position, size);
            changed |= UiThemeSetup.Text(t, theme, TextRole.Small, color);
            return t.GetComponent<TMP_Text>();
        }

        /// <summary>A bar (grey track + fill child) at the top-left based position, found or made.</summary>
        private static UiBar Bar(Transform parent, string name, Vector2 position, Vector2 size, TMP_Text text, UiTheme theme, ref bool changed)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(UiBar));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
                go.GetComponent<Image>().raycastTarget = false;
                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fill.layer = go.layer;
                fill.transform.SetParent(go.transform, false);
                fill.GetComponent<Image>().raycastTarget = false;
                t = go.transform;
                var topLeft = new Vector2(0f, 1f);
                Place(t, topLeft, topLeft, topLeft, position, size);
                changed = true;
            }
            else if (size != Vector2.zero)
            {
                var topLeft = new Vector2(0f, 1f);
                changed |= Place(t, topLeft, topLeft, topLeft, position, size);
            }
            var bar = t.GetComponent<UiBar>();
            var fillRect = (RectTransform)Find(t, "Fill");
            if (bar.Theme != theme || bar.Fill != fillRect || bar.Text != text)
            {
                bar.Set(theme, fillRect, text, bar.FillColor);
                UiThemeSetup.Dirty(bar);
                EditorUtility.SetDirty(fillRect.GetComponent<Image>());
                EditorUtility.SetDirty(fillRect);
                changed = true;
            }
            return bar;
        }

        internal static GameObject NewText(Transform parent, string name, string text)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.GetComponent<TMP_Text>().text = text;
            return go;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        internal static bool Place(Transform t, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rt = (RectTransform)t;
            if (rt.anchorMin == anchorMin && rt.anchorMax == anchorMax && rt.pivot == pivot && rt.anchoredPosition == position && rt.sizeDelta == size)
            {
                return false;
            }
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            EditorUtility.SetDirty(rt);
            return true;
        }

        private static bool SetArray(SerializedObject so, string field, UnityEngine.Object[] values)
        {
            SerializedProperty p = so.FindProperty(field) ?? throw new InvalidOperationException("no field " + field);
            bool changed = false;
            if (p.arraySize != values.Length)
            {
                p.arraySize = values.Length;
                changed = true;
            }
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty e = p.GetArrayElementAtIndex(i);
                if (e.objectReferenceValue != values[i])
                {
                    e.objectReferenceValue = values[i];
                    changed = true;
                }
            }
            return changed;
        }

        internal static Transform Find(Transform parent, string path)
        {
            return parent.Find(path) ?? throw new InvalidOperationException(parent.name + "/" + path + " is missing");
        }
    }
}
