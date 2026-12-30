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
    /// STEP 123-A: puts the shared look (UI_GUIDE.md) on the build screens — the build menu (cards, yellow Place), the button line
    /// shown while placing a building (yellow Build, grey Rotate and Cancel, a see-through band behind them, the status line in the
    /// theme's green and red) and the building window (grey Move, red Demolish) — hides the developer buttons under the build menu
    /// and while placing, and puts the production alert under the windows so it never covers one. Only the look changes; called by
    /// <see cref="UiThemeSetup.Run"/>. Running it again changes nothing.
    /// (건설 화면 모습: 건설 메뉴, 설치 버튼 줄, 건물 창, 개발용 버튼 숨김, 알림을 창 아래로)
    /// </summary>
    internal static class ConstructionUiSetup
    {
        public const string BuildLabel = "Build";
        public const float PlaceTop = 116f; // Place button from 20 to 116 above the card bottom

        public static bool Dress(Transform safe, UiTheme theme, List<string> changes)
        {
            bool changed = DressMenu(WorkerUiSetup.Find(safe, "BuildPanel"), theme);
            changed |= DressControls(WorkerUiSetup.Find(safe, "BuildControls"), theme);
            changed |= DressBuildingWindow(WorkerUiSetup.Find(safe, "BuildingPanel"), theme);
            changed |= WorkerUiSetup.HideDevButtons(UnityEngine.Object.FindAnyObjectByType<BuildMenuPanel>(FindObjectsInactive.Include), safe);
            changed |= WorkerUiSetup.HideDevButtons(UnityEngine.Object.FindAnyObjectByType<BuildPreviewController>(FindObjectsInactive.Include), safe);
            changed |= StatusColours(theme);
            changed |= AlertUnderWindows(safe);
            if (changed)
            {
                changes.Add("build windows");
            }
            return changed;
        }

        private static bool DressMenu(Transform panel, UiTheme theme)
        {
            bool changed = WorkerUiSetup.Window(panel, theme);
            foreach (Transform card in WorkerUiSetup.Find(panel, "Cards"))
            {
                changed |= UiThemeSetup.Image(card, theme, UiColorRole.PanelHeader);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(card, "NameText"), theme, TextRole.Heading, UiColorRole.Text);
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(card, "InfoText"), theme, TextRole.Body, UiColorRole.TextMuted);
                changed |= UiThemeSetup.Button(WorkerUiSetup.Find(card, "ChooseButton"), theme, ButtonRole.Primary);
                var place = (RectTransform)WorkerUiSetup.Find(card, "ChooseButton");
                if (place.offsetMax.y != PlaceTop) // 80 → 96 tall (finger size); the info text ends above it
                {
                    place.offsetMax = new Vector2(place.offsetMax.x, PlaceTop);
                    EditorUtility.SetDirty(place);
                    changed = true;
                }
            }
            return changed;
        }

        private static bool DressControls(Transform controls, UiTheme theme)
        {
            // a see-through band behind the buttons; it takes no taps, so the map under it can still be dragged
            bool changed = UiThemeSetup.Image(controls, theme, UiColorRole.Panel);
            var band = controls.GetComponent<Image>();
            if (band.raycastTarget)
            {
                band.raycastTarget = false;
                EditorUtility.SetDirty(band);
                changed = true;
            }
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(controls, "RotateButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(controls, "CancelButton"), theme, ButtonRole.Secondary);
            Transform build = WorkerUiSetup.Find(controls, "BuildButton");
            changed |= UiThemeSetup.Button(build, theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(controls, "StatusText"), theme, TextRole.Heading, UiColorRole.Text, false);
            TMP_Text label = build.GetComponentInChildren<TMP_Text>(true);
            if (label.text != BuildLabel) // "Build (STEP 094)" was left from development; the game writes the price while placing
            {
                label.text = BuildLabel;
                EditorUtility.SetDirty(label);
                changed = true;
            }
            return changed;
        }

        private static bool DressBuildingWindow(Transform panel, UiTheme theme)
        {
            bool changed = UiThemeSetup.Image(panel, theme, UiColorRole.Panel);
            changed |= UiThemeSetup.AccentLine(panel, true, theme);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "Header/TitleText"), theme, TextRole.Heading, UiColorRole.Text);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "Header/CloseButton"), theme, ButtonRole.Close);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "StatusText"), theme, TextRole.Body, UiColorRole.Text, false);
            foreach (string row in new[] { "UpkeepRow/", "UpgradeLevelRow/" })
            {
                changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, row + "Label"), theme, TextRole.Body, UiColorRole.TextMuted);
            }
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "UpkeepRow/UpkeepText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "UpgradeLevelRow/UpgradeLevelText"), theme, TextRole.Body, UiColorRole.Text);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "UpgradeRow/UpgradeButton"), theme, ButtonRole.Primary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ButtonRow/MoveButton"), theme, ButtonRole.Secondary);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ButtonRow/DemolishButton"), theme, ButtonRole.Danger);
            changed |= UiThemeSetup.Text(WorkerUiSetup.Find(panel, "ConfirmText"), theme, TextRole.Body, UiColorRole.Gold);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ConfirmRow/ConfirmButton"), theme, ButtonRole.Danger);
            changed |= UiThemeSetup.Button(WorkerUiSetup.Find(panel, "ConfirmRow/KeepButton"), theme, ButtonRole.Secondary);
            return changed;
        }

        /// <summary>The status lines chosen by the code take the theme's colours: green / red while placing, green / grey in the building window.</summary>
        private static bool StatusColours(UiTheme theme)
        {
            var preview = UnityEngine.Object.FindAnyObjectByType<BuildPreviewController>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("BuildPreviewController is missing");
            bool changed = SetColour(preview, "_canPlaceTextColor", theme.ColorOf(UiColorRole.Money));
            changed |= SetColour(preview, "_blockedTextColor", theme.ColorOf(UiColorRole.Danger));
            var window = UnityEngine.Object.FindAnyObjectByType<BuildingInfoPanel>(FindObjectsInactive.Include)
                ?? throw new InvalidOperationException("BuildingInfoPanel is missing");
            changed |= SetColour(window, "_canColor", theme.ColorOf(UiColorRole.Money));
            changed |= SetColour(window, "_lockedColor", theme.ColorOf(UiColorRole.TextMuted));
            return changed;
        }

        internal static bool SetColour(Component c, string field, Color value)
        {
            var so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty(field) ?? throw new InvalidOperationException("no " + field + " on " + c.GetType().Name);
            if (p.colorValue == value)
            {
                return false;
            }
            p.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>The production alert sits just before the top bar, so every window (they all come later) is drawn over it.</summary>
        private static bool AlertUnderWindows(Transform safe)
        {
            Transform alert = WorkerUiSetup.Find(safe, "AlertNotice");
            Transform topBar = WorkerUiSetup.Find(safe, "TopBar");
            if (alert.GetSiblingIndex() == topBar.GetSiblingIndex() - 1)
            {
                return false;
            }
            alert.SetSiblingIndex(topBar.GetSiblingIndex());
            return true;
        }
    }
}
