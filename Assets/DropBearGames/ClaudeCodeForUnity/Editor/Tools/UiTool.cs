// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Simulate uGUI interaction while the game is in Play mode: click a Button, submit a
    /// selectable, flip a Toggle, or type into an input field. This lets the MCP client drive
    /// a real UI flow (open a menu, press Confirm, enter a value) for play-mode testing without
    /// writing throwaway automation scripts. Clicks are routed through the same event pipeline
    /// the EventSystem uses, so onClick/onValueChanged listeners fire exactly as if a user acted.
    /// </summary>
    internal sealed class UiTool : IClaudeTool
    {
        public string Name => "ui_click";

        public string Description =>
            "Simulate uGUI interaction in Play mode on the GameObject at 'path'. Actions: " +
            "'click' (routes a pointer-click through ExecuteEvents, which fires a Button's onClick and any " +
            "IPointerClickHandler), 'submit' (fires the submit handler), 'toggle' (flips a Toggle's isOn), " +
            "'set_text' (sets a UnityEngine.UI.InputField or a TextMeshPro TMP_InputField to 'value'). " +
            "Requires Play mode; the target must be active and, if it is a Selectable, interactable. " +
            "DISABLED by default — enable 'Allow play-mode automation' in Project Settings > MCP for Unity.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "path",   PropertyDef.String("Hierarchy path to the target UI GameObject, e.g. 'Canvas/Panel/PlayButton'. Required.") },
                { "action", PropertyDef.StringEnum(
                    "Interaction to simulate (default 'click').",
                    "click", "submit", "toggle", "set_text") },
                { "value",  PropertyDef.String("Text to set for the 'set_text' action.") }
            },
            Required = new List<string> { "path" }
        };

        public string Execute(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowPlayModeAutomation)
                throw new ToolExecutionException(
                    "ui_click is disabled. Enable 'Allow play-mode automation' in " +
                    "Project Settings > MCP for Unity.");

            if (!Application.isPlaying)
                throw new ToolExecutionException("ui_click only works in Play mode. Enter Play mode first.");

            var go = SceneObjects.Require(inputJson); // resolves & validates 'path'
            if (!go.activeInHierarchy)
                throw new ToolExecutionException($"Target '{go.name}' is not active in the hierarchy.");

            SimpleJson.TryGetString(inputJson, "action", out string action);
            if (string.IsNullOrEmpty(action)) action = "click";

            // A non-interactable Selectable would ignore real user input, so refuse rather than
            // silently do nothing — set_text included, since a disabled field rejects edits too.
            Selectable selectable = go.GetComponent<Selectable>();
            if (selectable != null && !selectable.IsInteractable())
                throw new ToolExecutionException(
                    $"Target '{go.name}' has a {selectable.GetType().Name} that is not interactable.");

            switch (action)
            {
                case "click":    return Click(go);
                case "submit":   return Submit(go);
                case "toggle":   return ToggleAction(go);
                case "set_text": return SetText(go, inputJson);
                default:
                    throw new ToolExecutionException(
                        $"Unknown action '{action}'. Use: click, submit, toggle, set_text.");
            }
        }

        #region Actions

        // A Button's OnPointerClick invokes onClick internally, so routing the pointerClick event is
        // the single correct mechanism: it exercises the real listener path AND avoids the double-fire
        // that calling Button.onClick.Invoke() on top of it would cause.
        private static string Click(GameObject go)
        {
            RequireEventSystem();
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            };

            bool handled = ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
            if (handled)
                return $"Clicked '{SceneObjects.GetPath(go)}' (pointerClick dispatched).";

            return $"No pointer-click handler on '{SceneObjects.GetPath(go)}' — nothing responded to the click " +
                   "(is it a Button/interactable, or should you target a parent that handles the click?).";
        }

        private static string Submit(GameObject go)
        {
            RequireEventSystem();
            var data = new BaseEventData(EventSystem.current);
            bool handled = ExecuteEvents.Execute(go, data, ExecuteEvents.submitHandler);
            return handled
                ? $"Submitted '{SceneObjects.GetPath(go)}'."
                : $"No submit handler on '{SceneObjects.GetPath(go)}' — nothing responded to submit.";
        }

        private static string ToggleAction(GameObject go)
        {
            Toggle toggle = go.GetComponent<Toggle>();
            if (toggle == null)
                throw new ToolExecutionException($"No Toggle component on '{go.name}'.");

            bool previous = toggle.isOn;
            toggle.isOn = !previous; // setting isOn fires onValueChanged just as a user click would
            return $"Toggled '{SceneObjects.GetPath(go)}' isOn: {previous} -> {toggle.isOn}";
        }

        private static string SetText(GameObject go, string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "value", out string value);
            if (value == null)
                throw new ToolExecutionException("'value' is required for set_text.");

            // Prefer the built-in uGUI InputField (always present with the ugui package).
            InputField input = go.GetComponent<InputField>();
            if (input != null)
            {
                string previous = input.text;
                input.text = value; // fires onValueChanged; onEndEdit fires on defocus in-game
                return $"Set InputField text on '{SceneObjects.GetPath(go)}': \"{previous}\" -> \"{value}\"";
            }

            // TextMeshPro may not be installed, so reach TMP_InputField (and its 'text' property)
            // purely by reflection — no compile-time dependency on the TMPro assembly.
            Component tmp = FindComponentByTypeName(go, "TMPro.TMP_InputField");
            if (tmp != null)
            {
                PropertyInfo textProp = tmp.GetType().GetProperty(
                    "text", BindingFlags.Public | BindingFlags.Instance);
                if (textProp == null || !textProp.CanWrite)
                    throw new ToolExecutionException(
                        "Found a TMP_InputField but could not access its writable 'text' property.");
                string previous = textProp.GetValue(tmp, null) as string;
                textProp.SetValue(tmp, value, null);
                return $"Set TMP_InputField text on '{SceneObjects.GetPath(go)}': \"{previous}\" -> \"{value}\"";
            }

            throw new ToolExecutionException(
                $"No InputField or TMP_InputField on '{go.name}'; set_text has nothing to write to.");
        }

        #endregion

        #region Helpers

        private static void RequireEventSystem()
        {
            if (EventSystem.current == null)
                throw new ToolExecutionException(
                    "No active EventSystem in the scene. uGUI event dispatch needs one " +
                    "(add a GameObject with an EventSystem component).");
        }

        /// <summary>
        /// Finds the first component on the object whose type — or any of its base types —
        /// has the given fully-qualified name. Used to reach optional types (e.g. TMPro) by
        /// name without a hard assembly reference.
        /// </summary>
        private static Component FindComponentByTypeName(GameObject go, string fullName)
        {
            foreach (Component c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                Type t = c.GetType();
                while (t != null)
                {
                    if (t.FullName == fullName) return c;
                    t = t.BaseType;
                }
            }
            return null;
        }

        #endregion
    }
}
