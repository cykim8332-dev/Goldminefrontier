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
    /// STEP 122-B: puts the shared look (UI_GUIDE.md) on the equipment and business windows — the shop (cards, yellow Buy), the
    /// equipment window (fuel, load and durability bars, Refuel / Repair / Upgrade), the vein window (remaining ore bar, yellow
    /// Assign), the stats window — and makes the production alert (a notice above the others and a red mark on the Stats button,
    /// <see cref="AlertNotice"/>). Only the look and the alert are added; called by <see cref="UiThemeSetup.Run"/>. Running it again
    /// changes nothing.
    /// (장비·경영 화면 모습: 상점, 장비 창 막대, 광맥 창 막대, 통계 창, 생산 알림과 Stats 버튼 느낌표)
    /// </summary>
    internal static class ManagementUiSetup
    {
        public const float RowBarHeight = 8f;
        public const float RowLabelWidth = 170f;
        public const float MarkSize = 40f;
        public static readonly Vector2 AlertSize = new Vector2(1500f, 84f);
        public const float AlertY = 328f; // above the payroll (40), costs (136) and build (232) notices

        public static bool Dress(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = DressShop(WorkerUiSetup.Find(safe, "ShopPanel"), theme);
            changed |= DressStats(WorkerUiSetup.Find(safe, "StatsPanel"), theme);
            changed |= WorkerUiSetup.HideDevButtons(UnityEngine.Object.FindAnyObjectByType<ShopPanel>(FindObjectsInactive.Include), safe);
            changed |= WorkerUiSetup.HideDevButtons(UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include), safe);
            changed |= DressEquipment(WorkerUiSetup.Find(safe, "EquipmentPanel"), theme);
            changed |= DressVein(WorkerUiSetup.Find(safe, "VeinPanel"), theme);
            changed |= Alert(safe, theme);
            if (changed)
            {
                changes.Add("equipment and business windows");
            }
            return changed;
        }

        // ------------------------------------------------------------------ shop and stats

        private static bool DressShop(Transform panel, UiTheme theme)
        {
            bool changed = WorkerUiSetup.Window(panel, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "MessageText"), theme, TextRole.Body, UiColorRole.Gold);
            foreach (Transform card in WorkerUiSetup.Find(panel, "Cards"))
            {
                changed |= UiThemeSetup.Image(card, theme, UiColorRole.PanelHeader);
                Transform content = WorkerUiSetup.Find(card, "Content");
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(content, "NameText"), theme, TextRole.Heading, UiColorRole.Text);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(content, "KindText"), theme, TextRole.Body, UiColorRole.TextMuted);
                foreach (string name in new[] { "PerformanceText", "FuelText", "UpkeepText", "TechniqueText" })
                {
                    changed |= UiThemeSetup.Text(WorkerUiSetup.Find(content, name), theme, TextRole.Body, UiColorRole.Text);
                }
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(content, "OwnedText"), theme, TextRole.Body, UiColorRole.TextMuted);
                changed |= UiThemeSetup.Button(WorkerUiSetup.Find(content, "BuyButton"), theme, ButtonRole.Primary);
            }
            return changed;
        }

        private static bool DressStats(Transform panel, UiTheme theme)
        {
            bool changed = WorkerUiSetup.Window(panel, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "TableText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StagesTitle"), theme, TextRole.Small, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StagesText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "SummaryText"), theme, TextRole.Body, UiColorRole.Text);
            return changed;
        }

        // ------------------------------------------------------------------ info windows

        /// <summary>Panel, accent line, header title and close button of a small info window.</summary>
        private static bool InfoWindow(Transform panel, UiTheme theme)
        {
            bool changed = UiThemeSetup.Image(panel, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(panel, true, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "Header/TitleText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/CloseButton"), theme, ButtonRole.Close);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            return changed;
        }

        /// <summary>A "Label · value" line: muted label, value in the body font (colour kept when the code chooses it).</summary>
        private static bool Row(Transform row, UiTheme theme, string valueName, bool codeColour = false)
        {
            bool changed = UiThemeSetup.Text(WorkerUiSetup.Find(row, "Label"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(row, valueName), theme, TextRole.Body, UiColorRole.Text, !codeColour);
            return changed;
        }

        private static bool DressEquipment(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            changed |= Row(WorkerUiSetup.Find(panel, "KindRow"), theme, "TypeText");
            changed |= Row(WorkerUiSetup.Find(panel, "OperatorRow"), theme, "OperatorText");
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "OperatorRow/ReleaseButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "OperatorRow/PickButton"), theme, ButtonRole.Secondary);
            changed |= Row(WorkerUiSetup.Find(panel, "FuelRow"), theme, "FuelText");
            changed |= Row(WorkerUiSetup.Find(panel, "LoadRow"), theme, "LoadText");
            changed |= Row(WorkerUiSetup.Find(panel, "DurabilityRow"), theme, "DurabilityText", true);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ServiceRow/RefuelButton"), theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ServiceRow/RepairButton"), theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "DriveRow/DriveButton"), theme, ButtonRole.Secondary);
            changed |= Row(WorkerUiSetup.Find(panel, "UpgradeLevelRow"), theme, "UpgradeLevelText");
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "UpgradeRow/UpgradeButton"), theme, ButtonRole.Primary);

            UiBar fuel = RowBar(WorkerUiSetup.Find(panel, "FuelRow"), theme, ref changed);
            UiBar load = RowBar(WorkerUiSetup.Find(panel, "LoadRow"), theme, ref changed);
            UiBar durability = RowBar(WorkerUiSetup.Find(panel, "DurabilityRow"), theme, ref changed);
            var window = UnityEngine.Object.FindAnyObjectByType<EquipmentInfoPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("EquipmentInfoPanel is missing");
            var so = new SerializedObject(window);
            if (UiThemeSetup.SetRef(so, "_fuelBar", fuel) | UiThemeSetup.SetRef(so, "_loadBar", load) | UiThemeSetup.SetRef(so, "_durabilityBar", durability))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        private static bool DressVein(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            foreach ((string row, string value) in new[]
            {
                ("RemainingRow", "RemainingText"), ("GradeRow", "GradeText"), ("HardnessRow", "HardnessText"),
                ("DifficultyRow", "DifficultyText"), ("WorkersRow", "WorkersText"), ("ProducedRow", "ProducedText")
            })
            {
                changed |= Row(WorkerUiSetup.Find(panel, row), theme, value);
            }
            for (int i = 1; i <= 3; i++)
            {
                Transform spot = WorkerUiSetup.Find(panel, "SpotRow" + i);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(spot, "NameText"), theme, TextRole.Body, UiColorRole.Text, false);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(spot, "RateText"), theme, TextRole.Small, UiColorRole.TextMuted, false);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(spot, "StatusText"), theme, TextRole.Small, UiColorRole.Text, false);
                changed |= UiThemeSetup.Button(WorkerUiSetup.Find(spot, "RemoveButton"), theme, ButtonRole.Secondary);
            }
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "ExcavatorRow/Label"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "ExcavatorRow/StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ExcavatorRow/ActionButton"), theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "OperatorRow/Label"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "OperatorRow/SeatText"), theme, TextRole.Body, UiColorRole.Text, false);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "OperatorRow/ReleaseButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "OperatorRow/PickButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ButtonRow/AssignButton"), theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ButtonRow/StopButton"), theme, ButtonRole.Secondary);

            UiBar remaining = RowBar(WorkerUiSetup.Find(panel, "RemainingRow"), theme, ref changed);
            var window = UnityEngine.Object.FindAnyObjectByType<VeinInfoPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("VeinInfoPanel is missing");
            var so = new SerializedObject(window);
            if (UiThemeSetup.SetRef(so, "_remainingBar", remaining))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }

        /// <summary>A thin bar along the bottom of a "Label · value" line, under the value (outside the row's layout).</summary>
        private static UiBar RowBar(Transform row, UiTheme theme, ref bool changed) =>
            RowBar(row, theme, ref changed, RowLabelWidth + 10f, 0f, RowBarHeight);

        /// <summary>A thin bar along the bottom of a row from <paramref name="left"/> to <paramref name="right"/> (negative = in from the right edge).</summary>
        internal static UiBar RowBar(Transform row, UiTheme theme, ref bool changed, float left, float right, float height)
        {
            Transform t = row.Find("Bar");
            if (t == null)
            {
                var go = new GameObject("Bar", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(UiBar));
                go.layer = row.gameObject.layer;
                go.transform.SetParent(row, false);
                go.GetComponent<LayoutElement>().ignoreLayout = true;
                go.GetComponent<Image>().raycastTarget = false;
                var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fill.layer = go.layer;
                fill.transform.SetParent(go.transform, false);
                fill.GetComponent<Image>().raycastTarget = false;
                t = go.transform;
                changed = true;
            }
            var rt = (RectTransform)t;
            var min = new Vector2(left, 2f);
            var max = new Vector2(right, 2f + height);
            if (rt.anchorMin != Vector2.zero || rt.anchorMax != new Vector2(1f, 0f) || rt.offsetMin != min || rt.offsetMax != max)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = min;
                rt.offsetMax = max;
                EditorUtility.SetDirty(rt);
                changed = true;
            }
            var bar = t.GetComponent<UiBar>();
            var fillRect = (RectTransform)WorkerUiSetup.Find(t, "Fill");
            if (bar.Theme != theme || bar.Fill != fillRect)
            {
                bar.Set(theme, fillRect, null, bar.FillColor);
                UiThemeSetup.Dirty(bar);
                EditorUtility.SetDirty(fillRect);
                changed = true;
            }
            return bar;
        }

        // ------------------------------------------------------------------ alert

        private static bool Alert(Transform safe, UiTheme theme)
        {
            bool changed = false;
            Transform notice = safe.Find("AlertNotice");
            if (notice == null)
            {
                var go = new GameObject("AlertNotice", typeof(RectTransform), typeof(Image), typeof(Button));
                go.layer = safe.gameObject.layer;
                go.transform.SetParent(safe, false);
                go.transform.SetSiblingIndex(WorkerUiSetup.Find(safe, "BuildNotice").GetSiblingIndex() + 1);
                go.GetComponent<Button>().targetGraphic = go.GetComponent<Image>();
                GameObject text = WorkerUiSetup.NewText(go.transform, "Text", "");
                var rt = (RectTransform)text.transform;
                WorkerUiSetup.Stretch(rt);
                rt.offsetMin = new Vector2(24f, 0f);
                rt.offsetMax = new Vector2(-24f, 0f);
                TMP_Text tmp = text.GetComponent<TMP_Text>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableAutoSizing = true;
                tmp.raycastTarget = false;
                go.SetActive(false);
                notice = go.transform;
                changed = true;
            }
            changed |= WorkerUiSetup.Place(notice, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, AlertY), AlertSize);
            changed |= UiThemeSetup.Image(notice, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(notice, "Text"), theme, TextRole.Heading, UiColorRole.Gold);

            Transform stats = WorkerUiSetup.Find(safe, "StatsButton");
            Transform mark = stats.Find("AlertMark");
            if (mark == null)
            {
                var go = new GameObject("AlertMark", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                go.layer = stats.gameObject.layer;
                go.transform.SetParent(stats, false);
                go.GetComponent<LayoutElement>().ignoreLayout = true;
                go.GetComponent<Image>().raycastTarget = false;
                GameObject text = WorkerUiSetup.NewText(go.transform, "Text", AlertFormat.Mark);
                WorkerUiSetup.Stretch((RectTransform)text.transform);
                TMP_Text tmp = text.GetComponent<TMP_Text>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                go.SetActive(false);
                mark = go.transform;
                changed = true;
            }
            changed |= WorkerUiSetup.Place(mark, Vector2.one, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(MarkSize, MarkSize));
            changed |= UiThemeSetup.Image(mark, theme, UiColorRole.Danger);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(mark, "Text"), theme, TextRole.Heading, UiColorRole.Text);

            Transform hud = safe.parent;
            var alert = hud.GetComponent<AlertNotice>();
            if (alert == null)
            {
                alert = hud.gameObject.AddComponent<AlertNotice>();
                changed = true;
            }
            var so = new SerializedObject(alert);
            bool refs = UiThemeSetup.SetRef(so, "_root", notice.gameObject);
            refs |= UiThemeSetup.SetRef(so, "_text", WorkerUiSetup.Find(notice, "Text").GetComponent<TMP_Text>());
            refs |= UiThemeSetup.SetRef(so, "_button", notice.GetComponent<Button>());
            refs |= UiThemeSetup.SetRef(so, "_background", notice.GetComponent<ThemedImage>());
            refs |= UiThemeSetup.SetRef(so, "_themedText", WorkerUiSetup.Find(notice, "Text").GetComponent<ThemedText>());
            refs |= UiThemeSetup.SetRef(so, "_statsMark", mark.gameObject);
            refs |= UiThemeSetup.SetRef(so, "_statsPanel", UnityEngine.Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include));
            if (refs)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }
    }
}
