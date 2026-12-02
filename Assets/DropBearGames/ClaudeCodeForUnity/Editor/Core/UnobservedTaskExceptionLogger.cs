// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Surfaces unobserved Task exceptions to the Unity Console. Without this, a fire-and-forget
    /// <c>Task.Run(...)</c> whose lambda throws will have its exception silently swallowed by the
    /// TaskScheduler at GC time — exactly the failure mode that hid the EditorPrefs main-thread
    /// bug for so long. Subscribed once on domain reload.
    /// </summary>
    [InitializeOnLoad]
    internal static class UnobservedTaskExceptionLogger
    {
        static UnobservedTaskExceptionLogger()
        {
            TaskScheduler.UnobservedTaskException -= OnUnobserved;
            TaskScheduler.UnobservedTaskException += OnUnobserved;
        }

        private static void OnUnobserved(object sender, UnobservedTaskExceptionEventArgs e)
        {
            // Debug.LogError is safe to call from any thread.
            Debug.LogError($"[ClaudeCode] Unobserved Task exception: {e.Exception}");
            e.SetObserved();
        }
    }
}
