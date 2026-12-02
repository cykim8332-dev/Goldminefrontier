// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Editor lifecycle events surfaced to the MCP transport's wait_for_event
    /// long-poll. Deliberately fires BEFORE the domain reload each transition
    /// causes (ExitingEditMode / ExitingPlayMode), because a waiter parked in
    /// the old domain can only be answered while that domain is still alive —
    /// EnteredPlayMode happens in the NEW domain, after every parked connection
    /// has been torn down with the server.
    /// </summary>
    [InitializeOnLoad]
    internal static class EditorEvents
    {
        public const string PLAY_MODE_STARTING = "play_mode_starting";
        public const string PLAY_MODE_EXITING  = "play_mode_exiting";

        /// <summary>Raised on the MAIN thread with the event's name.</summary>
        public static event Action<string> EventFired;

        static EditorEvents()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            switch (change)
            {
                case PlayModeStateChange.ExitingEditMode:
                    Fire(PLAY_MODE_STARTING);
                    break;
                case PlayModeStateChange.ExitingPlayMode:
                    Fire(PLAY_MODE_EXITING);
                    break;
            }
        }

        private static void Fire(string eventName)
        {
            try
            {
                EventFired?.Invoke(eventName);
            }
            catch (Exception ex)
            {
                // A listener throwing must never break the play-mode transition.
                Debug.LogWarning($"[MCP for Unity] Event listener threw on '{eventName}': {ex.Message}");
            }
        }
    }
}
