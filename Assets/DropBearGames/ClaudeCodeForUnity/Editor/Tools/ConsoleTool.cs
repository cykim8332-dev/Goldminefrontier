// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Reads entries from the Unity Editor Console window (compile errors, runtime
    /// exceptions, warnings, and Debug.Log output). Mirrors what a developer sees in
    /// the Console — including messages logged before this session connected — by
    /// reading the internal <c>UnityEditor.LogEntries</c> API via reflection.
    /// </summary>
    internal sealed class ConsoleTool : IClaudeTool
    {
        public string Name => "read_console";

        public string Description =>
            "Read entries from the Unity Editor Console (compile errors, exceptions, warnings, " +
            "Debug.Log output), or clear the Console. Returns a summary count plus the most recent " +
            "entries, optionally filtered by type. Use this to check for compile errors after editing " +
            "scripts, for runtime errors after entering Play mode, AND to read Debug.Log output when " +
            "debugging game logic (e.g. verifying values, tracing execution flow). Use filter='log' to " +
            "see only Debug.Log/LogWarning messages, or leave filter unset to see everything.\n\n" +
            "CURSOR PATTERN (poll for NEW entries only): every read response ends with a line " +
            "'nextCursor: <N>' where N is the current total Console row count. Pass that value back as " +
            "'since' on the next call to receive only entries added after it — ideal for tailing the " +
            "Console across a Play session or a recompile without re-reading old lines. If the Console " +
            "is cleared between calls (total drops below your 'since'), the cursor auto-resets to 0 and " +
            "the response says so. Set action='clear' to empty the Console (returns nextCursor: 0).";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action",             PropertyDef.StringEnum("'read' (default) returns entries; 'clear' empties the Console.", "read", "clear") },
                { "filter",             PropertyDef.StringEnum("Only return entries of this type (default 'all').", "all", "error", "warning", "log") },
                { "count",              PropertyDef.Int("Maximum number of entries to return, most recent first (default 50, max 500).") },
                { "since",              PropertyDef.Int("Cursor: only return entries whose Console row index is >= this value. Pass back the 'nextCursor' from a previous response to receive only NEW entries. Omit (or 0) to read from the start.") },
                { "include_stacktrace", PropertyDef.Bool("Include the full stack trace for each entry (default false — only the first message line is returned).") }
            },
            Required = new List<string>()
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);
            if (string.IsNullOrEmpty(action)) action = "read";
            action = action.ToLowerInvariant();

            EnsureReflection();

            if (action == "clear")
            {
                _clear.Invoke(null, null);
                return "Console cleared.\nnextCursor: 0";
            }
            if (action != "read")
                throw new ToolExecutionException($"Unknown action '{action}'. Use: read, clear");

            SimpleJson.TryGetString(inputJson, "filter", out string filter);
            SimpleJson.TryGetInt(inputJson, "count", out int count);
            SimpleJson.TryGetBool(inputJson, "include_stacktrace", out bool includeStack);
            SimpleJson.TryGetInt(inputJson, "since", out int since);

            if (string.IsNullOrEmpty(filter)) filter = "all";
            filter = filter.ToLowerInvariant();
            if (count <= 0) count = 50;
            if (count > 500) count = 500;
            if (since < 0) since = 0;

            // Totals across the whole console (independent of the filter/count window).
            int errorCount = 0, warningCount = 0, logCount = 0;
            object[] countArgs = { errorCount, warningCount, logCount };
            _getCountsByType.Invoke(null, countArgs);
            errorCount   = (int)countArgs[0];
            warningCount = (int)countArgs[1];
            logCount     = (int)countArgs[2];

            var sb = new StringBuilder();
            sb.AppendLine($"Console: {errorCount} error(s), {warningCount} warning(s), {logCount} log(s).");

            // LogEntries must be read between Start/EndGettingEntries on the main thread.
            int total = (int)_startGettingEntries.Invoke(null, null);

            // Cursor handling: 'since' is a Console row index. If it now exceeds the total,
            // the Console was cleared (or shrank) since the client's last read — reset to 0.
            // NOTE: row indices are the CURRENT count, not a monotonic id, so a clear
            // followed by MORE new entries than the old cursor cannot be detected here;
            // that inherent ambiguity is accepted (documented in the tool Description).
            bool wasReset = false;
            int requestedSince = since;
            if (since > total)
            {
                wasReset = true;
                since = 0;
            }

            var collected = new List<string>();
            try
            {
                object entry = Activator.CreateInstance(_logEntryType);

                // Walk newest → oldest so the most recent entries are kept when capped.
                // Stop once we pass below the cursor: every remaining row has a lower index.
                for (int row = total - 1; row >= since && collected.Count < count; row--)
                {
                    _getEntryInternal.Invoke(null, new object[] { row, entry });

                    int mode = (int)_modeField.GetValue(entry);
                    string type = ClassifyMode(mode);

                    if (!MatchesFilter(type, filter)) continue;

                    string message = (string)_messageField.GetValue(entry) ?? "";
                    if (!includeStack)
                    {
                        // First non-empty line: trim leading newlines so a message that
                        // starts with '\n' doesn't render as a blank entry.
                        message = message.TrimStart('\r', '\n');
                        int nl = message.IndexOf('\n');
                        if (nl >= 0) message = message.Substring(0, nl);
                    }

                    collected.Add($"[{type}] {message.TrimEnd()}");
                }
            }
            finally
            {
                _endGettingEntries.Invoke(null, null);
            }

            if (wasReset)
                sb.AppendLine($"Note: Console shrank below your cursor (since={requestedSince} was > total={total}) — " +
                              "it was likely cleared. Cursor reset to 0; showing from the start.");

            // "new" only makes sense once the client is polling from a non-zero cursor.
            bool polling = since > 0;
            string scope = polling ? "new " : "";

            if (collected.Count == 0)
            {
                if (polling)
                    sb.AppendLine(filter == "all"
                        ? $"(no new entries since cursor {since})"
                        : $"(no new '{filter}' entries since cursor {since})");
                else
                    sb.AppendLine(filter == "all"
                        ? "(no entries)"
                        : $"(no '{filter}' entries)");

                // The row walk respects the Console window's OWN search box and severity
                // toggles, while the counts above do not. When they disagree, the human
                // at the editor has a filter active — say so instead of looking empty.
                if (total == 0 && errorCount + warningCount + logCount > 0)
                    sb.AppendLine("Note: the Console window has a search or severity filter active that is " +
                                  "hiding all rows from this reader. Clear the Console window's filter to read them.");

                sb.Append($"nextCursor: {total}");
                return sb.ToString();
            }

            sb.AppendLine($"Showing {collected.Count} most recent {scope}" +
                          (filter == "all" ? "" : $"'{filter}' ") + "entr" + (collected.Count == 1 ? "y" : "ies") + ":");
            for (int i = 0; i < collected.Count; i++)
            {
                sb.Append("  ");
                sb.AppendLine(collected[i]);
            }

            sb.Append($"nextCursor: {total}");
            return sb.ToString();
        }

        #region Mode classification

        private static bool MatchesFilter(string type, string filter)
        {
            if (filter == "all") return true;
            return string.Equals(type, filter, StringComparison.OrdinalIgnoreCase);
        }

        // Bit flags from the internal UnityEditor.ConsoleWindow.Mode enum (stable across Unity 5–6).
        private const int Mode_Error                = 1 << 0;
        private const int Mode_Assert               = 1 << 1;
        private const int Mode_Log                  = 1 << 2;   // Debug.Log (editor)
        private const int Mode_AssetImportError      = 1 << 6;
        private const int Mode_AssetImportWarning    = 1 << 7;
        private const int Mode_ScriptingError        = 1 << 8;
        private const int Mode_ScriptingWarning      = 1 << 9;
        private const int Mode_ScriptingLog          = 1 << 10;  // Debug.Log (runtime/Play mode)
        private const int Mode_ScriptCompileError    = 1 << 11;
        private const int Mode_ScriptCompileWarning  = 1 << 12;
        private const int Mode_StickyError           = 1 << 13;
        private const int Mode_ScriptingException    = 1 << 17;
        private const int Mode_GraphCompileError     = 1 << 20;
        private const int Mode_ScriptingAssertion    = 1 << 21;

        private const int ErrorMask =
            Mode_Error | Mode_Assert | Mode_AssetImportError | Mode_ScriptingError |
            Mode_ScriptCompileError | Mode_StickyError | Mode_ScriptingException |
            Mode_GraphCompileError | Mode_ScriptingAssertion;

        private const int WarningMask =
            Mode_AssetImportWarning | Mode_ScriptingWarning | Mode_ScriptCompileWarning;

        private const int LogMask =
            Mode_Log | Mode_ScriptingLog;

        private static string ClassifyMode(int mode)
        {
            if ((mode & ErrorMask)   != 0) return "error";
            if ((mode & WarningMask) != 0) return "warning";
            if ((mode & LogMask)     != 0) return "log";
            return "log"; // catch-all for any unlisted log-type bits
        }

        #endregion

        #region Reflection bindings

        private static Type           _logEntriesType;
        private static Type           _logEntryType;
        private static MethodInfo     _startGettingEntries;
        private static MethodInfo     _endGettingEntries;
        private static MethodInfo     _getEntryInternal;
        private static MethodInfo     _getCountsByType;
        private static MethodInfo     _clear;
        private static FieldInfo      _messageField;
        private static FieldInfo      _modeField;

        private static void EnsureReflection()
        {
            if (_logEntriesType != null) return;

            Assembly editorAsm = typeof(EditorApplication).Assembly;
            _logEntriesType = editorAsm.GetType("UnityEditor.LogEntries");
            _logEntryType   = editorAsm.GetType("UnityEditor.LogEntry");

            if (_logEntriesType == null || _logEntryType == null)
                throw new ToolExecutionException("Unable to access UnityEditor.LogEntries (internal API changed).");

            const BindingFlags STATIC = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            const BindingFlags INST   = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            _startGettingEntries = _logEntriesType.GetMethod("StartGettingEntries", STATIC);
            _endGettingEntries   = _logEntriesType.GetMethod("EndGettingEntries", STATIC);
            _getEntryInternal    = _logEntriesType.GetMethod("GetEntryInternal", STATIC);
            _getCountsByType     = _logEntriesType.GetMethod("GetCountsByType", STATIC);
            _clear               = _logEntriesType.GetMethod("Clear", STATIC);
            _messageField        = _logEntryType.GetField("message", INST);
            _modeField           = _logEntryType.GetField("mode", INST);

            if (_startGettingEntries == null || _endGettingEntries == null ||
                _getEntryInternal == null || _getCountsByType == null ||
                _clear == null ||
                _messageField == null || _modeField == null)
            {
                // Reset the WHOLE cache, not just the guard field, so no stale partial
                // bindings survive into the re-resolve on the next call.
                ResetReflectionCache();
                throw new ToolExecutionException("UnityEditor.LogEntries API surface not found (internal API changed).");
            }
        }

        private static void ResetReflectionCache()
        {
            _logEntriesType      = null;
            _logEntryType        = null;
            _startGettingEntries = null;
            _endGettingEntries   = null;
            _getEntryInternal    = null;
            _getCountsByType     = null;
            _clear               = null;
            _messageField        = null;
            _modeField           = null;
        }

        #endregion
    }
}
