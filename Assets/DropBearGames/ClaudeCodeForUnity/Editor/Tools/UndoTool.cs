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
    internal sealed class UndoTool : IClaudeTool
    {
        public string Name => "undo_action";
        public string Description =>
            "Inspect and drive the editor undo system. 'history' (always available) lists the undo and " +
            "redo stacks, most recent first — useful to check what a tool just changed or what a " +
            "perform_undo would rewind. 'perform_undo' / 'perform_redo' execute 'count' (default 1) " +
            "undo/redo steps, exactly like Ctrl+Z/Ctrl+Y, and are gated behind 'Allow undo/redo " +
            "control' because they rewind USER edits just as readily as tool edits — check 'history' " +
            "first. The record list is read via reflection over internal editor API; on Unity versions " +
            "where that is unavailable, 'history' degrades to reporting the current undo group only.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.", "history", "perform_undo", "perform_redo") },
                { "count", PropertyDef.Int("For perform actions: number of steps (default 1, max 20).") }
            },
            Required = new List<string> { "action" }
        };

        private const int MAX_RECORDS_SHOWN = 50;

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "history":      return History();
                case "perform_undo": return Perform(inputJson, undo: true);
                case "perform_redo": return Perform(inputJson, undo: false);
                default: throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        #region Private Methods

        private static string History()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Current undo group: {Undo.GetCurrentGroup()} ('{Undo.GetCurrentGroupName()}')");

            List<string> undoRecords, redoRecords;
            string sourceNote;
            if (!TryGetRecords(out undoRecords, out redoRecords, out sourceNote))
            {
                sb.AppendLine("Record list unavailable on this Unity version (reflection lookup failed); " +
                              "only the current group is reported.");
                return sb.ToString();
            }

            AppendStack(sb, "Undo stack", undoRecords);
            AppendStack(sb, "Redo stack", redoRecords);
            if (sourceNote != null) sb.AppendLine(sourceNote);
            return sb.ToString();
        }

        /// <summary>
        /// Reads the undo/redo record names via reflection. Primary: the two-list
        /// GetRecords(List, List) overload (present in 2019.4 through Unity 6 — the
        /// explicit Type[] matters because Unity 6 added more overloads, making a
        /// name-only lookup ambiguous). Fallback: GetRecords(List, ref int) where the
        /// cursor splits one combined list into undo [0..cursor) and redo [cursor..).
        /// </summary>
        private static bool TryGetRecords(out List<string> undoRecords, out List<string> redoRecords, out string sourceNote)
        {
            undoRecords = new List<string>();
            redoRecords = new List<string>();
            sourceNote = null;

            const BindingFlags FLAGS = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            Type undoType = typeof(Undo);

            try
            {
                MethodInfo twoLists = undoType.GetMethod("GetRecords", FLAGS, null,
                    new[] { typeof(List<string>), typeof(List<string>) }, null);
                if (twoLists != null)
                {
                    twoLists.Invoke(null, new object[] { undoRecords, redoRecords });
                    if (undoRecords.Count > 0 || redoRecords.Count > 0)
                        return true;
                }

                MethodInfo cursorVariant = undoType.GetMethod("GetRecords", FLAGS, null,
                    new[] { typeof(List<string>), typeof(int).MakeByRefType() }, null);
                if (cursorVariant != null)
                {
                    var combined = new List<string>();
                    object[] args = { combined, 0 };
                    cursorVariant.Invoke(null, args);
                    int cursor = (int)args[1];
                    if (cursor < 0) cursor = 0;
                    if (cursor > combined.Count) cursor = combined.Count;

                    undoRecords.Clear();
                    redoRecords.Clear();
                    for (int i = 0; i < combined.Count; i++)
                        (i < cursor ? undoRecords : redoRecords).Add(combined[i]);
                    sourceNote = "(record split derived from the internal cursor position)";
                    return true;
                }

                // The two-list overload existed but both stacks were genuinely empty.
                return twoLists != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void AppendStack(StringBuilder sb, string label, List<string> records)
        {
            sb.AppendLine($"{label} ({records.Count}), most recent first:");
            if (records.Count == 0)
            {
                sb.AppendLine("  (empty)");
                return;
            }

            // Records arrive oldest-first; the interesting end is the top of the stack.
            int shown = 0;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                if (shown++ >= MAX_RECORDS_SHOWN)
                {
                    sb.AppendLine($"  ... {records.Count - MAX_RECORDS_SHOWN} older record(s) omitted.");
                    break;
                }
                sb.AppendLine($"  {records[i]}");
            }
        }

        private static string Perform(string inputJson, bool undo)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowUndoRedo)
                throw new ToolExecutionException(
                    "undo_action perform_undo/perform_redo is disabled. Enable 'Allow undo/redo control' in " +
                    "Project Settings > MCP for Unity (off by default — it rewinds the user's edits just as " +
                    "readily as tool edits; check 'history' first).");

            if (!SimpleJson.TryGetInt(inputJson, "count", out int count) || count <= 0)
                count = 1;
            if (count > 20) count = 20;

            int performed = 0;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (undo) Undo.PerformUndo();
                    else      Undo.PerformRedo();
                    performed++;
                }
            }
            catch (Exception ex)
            {
                return $"Performed {performed} of {count} {(undo ? "undo" : "redo")} step(s) before an error: " +
                       $"{ex.Message}. Current group: '{Undo.GetCurrentGroupName()}'.";
            }

            return $"Performed {performed} {(undo ? "undo" : "redo")} step(s). " +
                   $"Current group: '{Undo.GetCurrentGroupName()}'.";
        }

        #endregion
    }
}
