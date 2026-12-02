// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Records the last time a HUMAN interacted with the editor, so an MCP client can
    /// tell whether it is sharing the editor with a person (and back off / avoid
    /// disruptive actions) versus driving an unattended editor.
    ///
    /// Signals combined (all cheap, polled on EditorApplication.update):
    ///   - Selection.selectionChanged             — clicking objects in the hierarchy/scene.
    ///   - EditorWindow focus changes             — detected by watching the instance id of
    ///                                              EditorWindow.focusedWindow between update
    ///                                              ticks (no event exists for this).
    ///   - Legacy Input during Play mode          — Input.anyKey and mouse-position delta.
    ///
    /// LIMITATION: some tools in this package change Selection programmatically, which
    /// fires selectionChanged and is therefore mis-counted as user activity. Tools that
    /// do this routinely call <see cref="IgnoreNextSelectionChange"/> first; anything
    /// that slips through is accepted noise — treat "userActiveSecondsAgo" as a lower
    /// bound on idleness.
    /// </summary>
    [InitializeOnLoad]
    internal static class UserActivityMonitor
    {
        #region Private

        private const string KEY_LAST_TICKS = "ClaudeCode.UserActivity.LastUtcTicks";

        // Cheap in-domain mirror of the persisted value (avoids a SessionState read every tick).
        private static long _lastActivityUtcTicks;

        // Instance id of the previously-focused EditorWindow (0 == none). Storing the id
        // rather than the reference avoids pinning a closed window in memory.
        private static int _lastFocusedWindowId;

        // Last observed mouse position while polling legacy Input in Play mode.
        private static Vector3 _lastMousePosition;
        private static bool    _haveMouseBaseline;

        // Legacy Input throws if the project disabled the old Input Manager (new Input
        // System exclusive mode). We probe once, and on failure stop probing forever.
        private static bool _legacyInputUnavailable;

        // One-shot suppressor: tool-driven Selection changes arm this before mutating
        // Selection so the resulting selectionChanged is not counted as human activity.
        // The expiry bounds the damage if the expected event never fires.
        private static long _ignoreSelectionUntilUtcTicks;

        #endregion

        #region Unity Messages

        static UserActivityMonitor()
        {
            // Restore across domain reloads. Default 0 == "no activity recorded yet".
            string stored = SessionState.GetString(KEY_LAST_TICKS, "");
            long ticks;
            if (!string.IsNullOrEmpty(stored) &&
                long.TryParse(stored, NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks))
                _lastActivityUtcTicks = ticks;

            Selection.selectionChanged -= OnSelectionChanged;
            Selection.selectionChanged += OnSelectionChanged;

            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
        }

        #endregion

        #region Public Methods

        /// <summary>True once any human activity has been recorded this session.</summary>
        public static bool HasActivity => _lastActivityUtcTicks != 0;

        /// <summary>
        /// Whole seconds since the last recorded human interaction, or a negative value
        /// when nothing has been recorded yet (caller should render that as "unknown").
        /// </summary>
        public static double SecondsSinceLastActivity
        {
            get
            {
                if (_lastActivityUtcTicks == 0) return -1d;
                double seconds = (DateTime.UtcNow.Ticks - _lastActivityUtcTicks) / (double)TimeSpan.TicksPerSecond;
                return seconds < 0d ? 0d : seconds;
            }
        }

        /// <summary>"N" seconds-ago string for editor_state, or "unknown" when never seen.</summary>
        public static string FormatSecondsAgo()
        {
            if (_lastActivityUtcTicks == 0) return "unknown";
            return ((long)SecondsSinceLastActivity).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Arms a one-shot suppressor (expires after 1 second) so the NEXT
        /// selectionChanged is treated as tool-driven rather than human activity.
        /// Call immediately before a programmatic Selection mutation.
        /// </summary>
        public static void IgnoreNextSelectionChange()
        {
            _ignoreSelectionUntilUtcTicks = DateTime.UtcNow.Ticks + TimeSpan.TicksPerSecond;
        }

        #endregion

        #region Private Methods

        private static void OnSelectionChanged()
        {
            // Consume a pending one-shot suppression (tool-driven change, not a human).
            if (_ignoreSelectionUntilUtcTicks != 0)
            {
                bool stillValid = DateTime.UtcNow.Ticks <= _ignoreSelectionUntilUtcTicks;
                _ignoreSelectionUntilUtcTicks = 0;
                if (stillValid) return;
            }

            // NOTE: also fires for tool-driven selection changes (see class LIMITATION).
            MarkActivity();
        }

        private static void OnEditorUpdate()
        {
            PollFocusedWindow();

            if (EditorApplication.isPlaying)
                PollLegacyInput();
        }

        private static void PollFocusedWindow()
        {
            EditorWindow focused = EditorWindow.focusedWindow;
            int id = focused != null ? focused.GetInstanceID() : 0;

            if (id != _lastFocusedWindowId)
            {
                _lastFocusedWindowId = id;
                // A focus change to an actual window is a human switching context. Ignore
                // transitions to "no window" (id 0) which also happen when the editor loses
                // focus entirely and should not count as interaction.
                if (id != 0) MarkActivity();
            }
        }

        private static void PollLegacyInput()
        {
            if (_legacyInputUnavailable) return;

            try
            {
                if (Input.anyKey)
                {
                    MarkActivity();
                }

                Vector3 mouse = Input.mousePosition;
                if (!_haveMouseBaseline)
                {
                    _lastMousePosition = mouse;
                    _haveMouseBaseline = true;
                }
                else if ((mouse - _lastMousePosition).sqrMagnitude > 1f)
                {
                    _lastMousePosition = mouse;
                    MarkActivity();
                }
            }
            catch (Exception)
            {
                // Legacy Input Manager disabled — do not probe again this session.
                _legacyInputUnavailable = true;
            }
        }

        private static void MarkActivity()
        {
            _lastActivityUtcTicks = DateTime.UtcNow.Ticks;
            SessionState.SetString(KEY_LAST_TICKS,
                _lastActivityUtcTicks.ToString(CultureInfo.InvariantCulture));
        }

        #endregion
    }
}
