using System;
using System.Collections.Generic;
using GoldMineFrontier.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 123-B: puts the shared look (UI_GUIDE.md) on the defence and facility windows — the guard post (health bars, red Fire
    /// 110 × 64, the chosen order yellow, the wage next to the guard count so four guards fit above the menu), the gold vault
    /// (fill bar green / yellow / red), the crusher (hopper and output bars, taller buttons), the gold plant and the raid result
    /// (coloured numbers). Status colours chosen by the code take the theme's colours. Only the look changes; called by
    /// <see cref="UiThemeSetup.Run"/>. Running it again changes nothing.
    /// (경비 초소·금 창고·분쇄기·금 공장·습격 결과 창 모습)
    /// </summary>
    internal static class FacilityUiSetup
    {
        public const float FireWidth = 110f;
        public const float GuardRowHeight = 64f;
        public const float HealthBarHeight = 6f;
        public const float CrusherButtonHeight = 96f;
        public const float RequestRowHeight = 64f; // 58 → 64: with three requests the window still ends on screen
        public const float RequestButtonWidth = 140f;
        public const float StoreBarHeight = 8f;
        public const float HintHeight = 40f;
        public const int BottomPadding = 16;

        public static bool Dress(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = DressGuardPost(WorkerUiSetup.Find(safe, "GuardPostPanel"), theme);
            changed |= DressVault(WorkerUiSetup.Find(safe, "GoldVaultPanel"), theme);
            changed |= DressCrusher(WorkerUiSetup.Find(safe, "CrusherPanel"), theme);
            changed |= DressPlant(WorkerUiSetup.Find(safe, "GoldPlantPanel"), theme);
            changed |= DressRaidResult(WorkerUiSetup.Find(safe, "RaidResultPanel"), theme);
            if (changed)
            {
                changes.Add("defence and facility windows");
            }
            return changed;
        }

        // ------------------------------------------------------------------ shared

        private static bool InfoWindow(Transform panel, UiTheme theme, bool close = true)
        {
            bool changed = UiThemeSetup.Image(panel, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(panel, true, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "Header/TitleText"), theme, TextRole.Heading, UiColorRole.Text);
            if (close)
            {
                changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/CloseButton"), theme, ButtonRole.Close);
            }
            return changed;
        }

        private static bool Row(Transform panel, string row, string value, UiTheme theme)
        {
            bool changed = UiThemeSetup.Text(WorkerUiSetup.Find(panel, row + "/Label"), theme, TextRole.Body, UiColorRole.TextMuted);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, row + "/" + value), theme, TextRole.Body, UiColorRole.Text);
            return changed;
        }

        private static bool Upgrade(Transform panel, UiTheme theme)
        {
            bool changed = Row(panel, "UpgradeLevelRow", "UpgradeLevelText", theme);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "UpgradeRow/UpgradeButton"), theme, ButtonRole.Primary);
            return changed;
        }

        /// <summary>Sets a LayoutElement's size; a negative value is left alone.</summary>
        private static bool Size(Transform t, float width, float height)
        {
            var le = t.GetComponent<LayoutElement>() ?? throw new InvalidOperationException("no LayoutElement on " + t.name);
            bool changed = false;
            if (width >= 0f && (le.preferredWidth != width || le.minWidth != width))
            {
                le.preferredWidth = width;
                le.minWidth = width; // a long name must not squeeze the button
                changed = true;
            }
            if (height >= 0f && (le.preferredHeight != height || le.minHeight != height))
            {
                le.preferredHeight = height;
                le.minHeight = height;
                changed = true;
            }
            if (changed)
            {
                EditorUtility.SetDirty(le);
            }
            return changed;
        }

        private static bool Padding(Transform panel)
        {
            var column = panel.GetComponent<VerticalLayoutGroup>();
            if (column.padding.bottom == BottomPadding)
            {
                return false;
            }
            column.padding.bottom = BottomPadding;
            EditorUtility.SetDirty(column);
            return true;
        }

        private static bool Wire(Component c, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(c);
            if (!UiThemeSetup.SetRef(so, field, value))
            {
                return false;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static bool StateColours(Component c, UiTheme theme)
        {
            bool changed = ConstructionUiSetup.SetColour(c, "_runColor", theme.ColorOf(UiColorRole.Money));
            changed |= ConstructionUiSetup.SetColour(c, "_waitColor", theme.ColorOf(UiColorRole.Gold));
            changed |= ConstructionUiSetup.SetColour(c, "_stopColor", theme.ColorOf(UiColorRole.Danger));
            changed |= ConstructionUiSetup.SetColour(c, "_offColor", theme.ColorOf(UiColorRole.TextMuted));
            return changed;
        }

        private static T Component<T>() where T : UnityEngine.Object =>
            UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include) ?? throw new InvalidOperationException(typeof(T).Name + " is missing");

        // ------------------------------------------------------------------ guard post

        private static bool DressGuardPost(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/DevThiefButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/DevRaidButton"), theme, ButtonRole.Secondary);
            Transform count = WorkerUiSetup.Find(panel, "CountText");
            changed |= UiThemeSetup.Text(count, theme, TextRole.Heading, UiColorRole.Text);
            changed |= Row(panel, "ZoneRow", "ZoneText", theme);

            // the wage moves next to the guard count ("Guards 3 / 4 ...... $120 / day each"), so four guard lines fit above the menu
            Transform wage = panel.Find("WageRow/WageText") ?? WorkerUiSetup.Find(count, "WageText");
            if (wage.parent != count)
            {
                wage.SetParent(count, false);
                var le = wage.GetComponent<LayoutElement>() ?? wage.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
                var rt = (RectTransform)wage;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                var text = wage.GetComponent<TMPro.TMP_Text>();
                text.alignment = TMPro.TextAlignmentOptions.MidlineRight;
                EditorUtility.SetDirty(text);
                changed = true;
            }
            changed |= UiThemeSetup.Text(wage, theme, TextRole.Body, UiColorRole.TextMuted);
            GameObject wageRow = WorkerUiSetup.Find(panel, "WageRow").gameObject;
            if (wageRow.activeSelf)
            {
                wageRow.SetActive(false);
                changed = true;
            }

            foreach (GuardRowView row in panel.GetComponentsInChildren<GuardRowView>(true))
            {
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(row.transform, "NameText"), theme, TextRole.Body, UiColorRole.Text);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(row.transform, "InfoText"), theme, TextRole.Small, UiColorRole.Text);
                Transform fire = WorkerUiSetup.Find(row.transform, "FireButton");
                changed |= UiThemeSetup.Button(fire, theme, ButtonRole.Danger);
                changed |= Size(fire, FireWidth, GuardRowHeight);
                changed |= Size(row.transform, -1f, GuardRowHeight);
                UiBar health = ManagementUiSetup.RowBar(row.transform, theme, ref changed,
                    ManagementUiSetup.RowLabelWidth + 10f, -(FireWidth + 10f), HealthBarHeight);
                changed |= Wire(row, "_healthBar", health);
            }
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "HireRow/HireButton"), theme, ButtonRole.Primary);
            foreach (string order in new[] { "OrdersRow1/AutoButton", "OrdersRow1/MoveButton", "OrdersRow1/RetreatButton",
                         "OrdersRow2/DefendVaultButton", "OrdersRow2/FocusButton" })
            {
                Transform t = WorkerUiSetup.Find(panel, order);
                if (t.GetComponent<ThemedButton>() == null) // the game picks yellow / grey while it runs; only add it once
                {
                    changed |= UiThemeSetup.Button(t, theme, ButtonRole.Secondary);
                }
            }
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "OrdersHint"), theme, TextRole.Small, UiColorRole.Gold);
            changed |= Size(WorkerUiSetup.Find(panel, "OrdersHint"), -1f, HintHeight); // 54 → 40: with four guards the window ends above the menu
            changed |= Padding(panel);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "ConfirmText"), theme, TextRole.Body, UiColorRole.Gold);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ConfirmRow/ConfirmButton"), theme, ButtonRole.Danger);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ConfirmRow/KeepButton"), theme, ButtonRole.Secondary);
            return changed;
        }

        // ------------------------------------------------------------------ gold vault

        private static bool DressVault(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/DevFillButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            changed |= Row(panel, "StoredRow", "StoredText", theme);
            changed |= Row(panel, "CapacityRow", "CapacityText", theme);
            changed |= Row(panel, "FilledRow", "PercentText", theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "DoorText"), theme, TextRole.Body, UiColorRole.Text, false);
            foreach (string b in new[] { "RepairRow/RepairButton", "SellRow/SellSomeButton", "SellRow/SellAllButton" })
            {
                changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, b), theme, ButtonRole.Primary);
            }
            changed |= Upgrade(panel, theme);

            Transform barRow = WorkerUiSetup.Find(panel, "BarRow");
            var fill = (RectTransform)WorkerUiSetup.Find(barRow, "Fill");
            var bar = barRow.GetComponent<UiBar>();
            if (bar == null)
            {
                bar = barRow.gameObject.AddComponent<UiBar>();
                changed = true;
            }
            if (bar.Theme != theme || bar.Fill != fill)
            {
                bar.Set(theme, fill, null, UiColorRole.Money);
                UiThemeSetup.Dirty(bar);
                EditorUtility.SetDirty(fill);
                changed = true;
            }
            var window = Component<GoldVaultPanel>();
            changed |= Wire(window, "_bar", bar);
            changed |= ConstructionUiSetup.SetColour(window, "_okColor", theme.ColorOf(UiColorRole.Money));
            changed |= ConstructionUiSetup.SetColour(window, "_fullColor", theme.ColorOf(UiColorRole.Danger));
            return changed;
        }

        // ------------------------------------------------------------------ crusher

        private static bool DressCrusher(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "HopperRow/HopperText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "OutputRow/OutputText"), theme, TextRole.Body, UiColorRole.Text);
            UiBar hopper = ManagementUiSetup.RowBar(WorkerUiSetup.Find(panel, "HopperRow"), theme, ref changed, 0f, 0f, StoreBarHeight);
            UiBar output = ManagementUiSetup.RowBar(WorkerUiSetup.Find(panel, "OutputRow"), theme, ref changed, 0f, 0f, StoreBarHeight);
            foreach (string row in new[] { "CrusherRow", "AutoRow" })
            {
                Transform r = WorkerUiSetup.Find(panel, row);
                Transform button = r.GetChild(0);
                changed |= UiThemeSetup.Button(button, theme, ButtonRole.Secondary);
                changed |= Size(r, -1f, CrusherButtonHeight);
                changed |= Size(button, -1f, CrusherButtonHeight);
            }
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "RequestsTitleText"), theme, TextRole.Heading, UiColorRole.Text);
            for (int i = 0; ; i++)
            {
                Transform r = panel.Find("RequestRow" + i);
                if (r == null)
                {
                    break;
                }
                changed |= Size(r, -1f, RequestRowHeight);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(r, "RequestText"), theme, TextRole.Small, UiColorRole.Text);
                foreach (string b in new[] { "PriorityButton", "CancelButton" })
                {
                    Transform button = WorkerUiSetup.Find(r, b);
                    changed |= UiThemeSetup.Button(button, theme, ButtonRole.Secondary);
                    changed |= Size(button, RequestButtonWidth, RequestRowHeight);
                }
            }
            changed |= Upgrade(panel, theme);
            changed |= Padding(panel);
            var window = Component<CrusherPanel>();
            changed |= Wire(window, "_hopperBar", hopper);
            changed |= Wire(window, "_outputBar", output);
            changed |= StateColours(window, theme);
            return changed;
        }

        // ------------------------------------------------------------------ gold plant and raid result

        private static bool DressPlant(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            changed |= Row(panel, "FeedRow", "FeedText", theme);
            changed |= Row(panel, "RecoveryRow", "RecoveryText", theme);
            changed |= Row(panel, "MadeRow", "MadeText", theme);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "SwitchRow/SwitchButton"), theme, ButtonRole.Secondary);
            changed |= Upgrade(panel, theme);
            changed |= StateColours(Component<GoldPlantPanel>(), theme);
            return changed;
        }

        private static bool DressRaidResult(Transform panel, UiTheme theme)
        {
            bool changed = InfoWindow(panel, theme, false);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "BodyText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "OkRow/OkButton"), theme, ButtonRole.Primary);
            var window = Component<RaidResultPanel>();
            changed |= ConstructionUiSetup.SetColour(window, "_goodColor", theme.ColorOf(UiColorRole.Money));
            changed |= ConstructionUiSetup.SetColour(window, "_badColor", theme.ColorOf(UiColorRole.Danger));
            return changed;
        }
    }
}
