// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Tracks the outcome of the most recent script compilation and a per-session
    /// domain-reload counter, persisting both to <see cref="SessionState"/> so the
    /// information survives the domain reload that a successful compile triggers.
    /// An MCP client can read this (via editor_state) to answer "did my last edit
    /// compile, and what were the errors?" without racing the reload.
    ///
    /// ---------------------------------------------------------------------------
    /// COMPILE STATE MACHINE (and the domain-reload subtlety)
    /// ---------------------------------------------------------------------------
    /// Unity fires, in order:
    ///   compilationStarted(object)                       — a compile pass begins
    ///   assemblyCompilationFinished(path, messages[])    — once PER assembly; the
    ///                                                       CompilerMessage[] holds
    ///                                                       that assembly's errors
    ///   compilationFinished(object)                      — the whole pass ends
    ///
    /// The catch: when a compile SUCCEEDS and produces new assemblies, Unity reloads
    /// the app domain immediately afterwards. That reload can pre-empt (or race) our
    /// compilationFinished handler, and it wipes all non-persisted static state. A
    /// compile that FAILS does NOT reload the domain (the old assemblies stay loaded),
    /// so for failures compilationFinished always runs normally in the same domain.
    ///
    /// We exploit that asymmetry:
    ///   - compilationStarted            -> InProgress = true; clear errors; save.
    ///   - assemblyCompilationFinished   -> append this assembly's Error messages
    ///                                      (capped at MAX_ERRORS); save. (Failures
    ///                                      land their errors here BEFORE any reload,
    ///                                      and failures don't reload anyway.)
    ///   - compilationFinished           -> InProgress = false; Succeeded = (no
    ///                                      errors); stamp FinishTicks; save. Reliably
    ///                                      records FAILURES. For SUCCESSES it records
    ///                                      the truth IF it runs before the reload.
    ///
    ///   - [InitializeOnLoad] static ctor (runs on EVERY domain load) -> increment the
    ///     reload counter, then INFER a missed success: if the persisted record still
    ///     says InProgress == true, a compile started but compilationFinished never
    ///     persisted a result before the domain went away. Because a failed compile
    ///     never reloads (and would have recorded its errors), a reload with a still-
    ///     "in progress" record and zero recorded errors means the compile SUCCEEDED
    ///     and its post-success reload beat our handler. We finalise it as succeeded
    ///     at reload time. (If errors were somehow recorded, we finalise as failed.)
    ///
    /// Net effect: failures are captured by compilationFinished; successes are captured
    /// by compilationFinished when it wins the race, otherwise reconstructed by the
    /// static ctor on the very next domain load. Either way the persisted record is
    /// correct by the time any tool reads it.
    /// ---------------------------------------------------------------------------
    /// </summary>
    [InitializeOnLoad]
    internal static class CompileStatusTracker
    {
        #region Private

        private const string KEY_STATE   = "ClaudeCode.CompileStatus.State";
        private const string KEY_RELOADS = "ClaudeCode.CompileStatus.DomainReloads";
        private const int    MAX_ERRORS  = 20;

        #endregion

        #region Unity Messages

        static CompileStatusTracker()
        {
            // Every domain load lands here — count it first.
            int reloads = SessionState.GetInt(KEY_RELOADS, 0) + 1;
            SessionState.SetInt(KEY_RELOADS, reloads);

            // Reconstruct a success whose completion the reload swallowed (see class
            // comment). Only acts when a compile was left flagged "in progress".
            CompileRecord record = LoadRecord();
            if (record.HasRecord && record.InProgress)
            {
                record.InProgress  = false;
                record.Succeeded   = record.Errors.Count == 0;
                record.FinishTicks = DateTime.UtcNow.Ticks;
                SaveRecord(record);
            }

            // Subscribe for the NEXT compile pass. Guard against double-subscription
            // across reloads by removing first (harmless if not currently attached).
            CompilationPipeline.compilationStarted          -= OnCompilationStarted;
            CompilationPipeline.compilationStarted          += OnCompilationStarted;
            CompilationPipeline.assemblyCompilationFinished  -= OnAssemblyCompilationFinished;
            CompilationPipeline.assemblyCompilationFinished  += OnAssemblyCompilationFinished;
            CompilationPipeline.compilationFinished          -= OnCompilationFinished;
            CompilationPipeline.compilationFinished          += OnCompilationFinished;
        }

        #endregion

        #region Public Methods

        /// <summary>Number of app-domain loads observed this editor session (>= 1).</summary>
        public static int DomainReloadCount => SessionState.GetInt(KEY_RELOADS, 0);

        /// <summary>True once at least one compile has been observed/recorded this session.</summary>
        public static bool HasRecord => LoadRecord().HasRecord;

        /// <summary>
        /// One-line summary for the editor_state overview, e.g.
        /// "succeeded at 14:32:07, 0 error(s)" or "failed at 14:35:11, 3 error(s)".
        /// Returns "unknown" when no compile has been recorded yet this session.
        /// </summary>
        public static string FormatSummary()
        {
            CompileRecord record = LoadRecord();
            if (!record.HasRecord) return "unknown";

            if (record.InProgress)
                return "in progress (compiling now)";

            string outcome = record.Succeeded ? "succeeded" : "failed";
            string when    = FormatLocalTime(record.FinishTicks != 0 ? record.FinishTicks : record.StartTicks);
            return $"{outcome} at {when}, {record.Errors.Count} error(s)";
        }

        /// <summary>
        /// Full multi-line detail for the editor_state 'compile_status' action, including
        /// the stored error lines (file(line): message).
        /// </summary>
        public static string FormatDetail()
        {
            CompileRecord record = LoadRecord();
            var sb = new StringBuilder();

            if (!record.HasRecord)
            {
                sb.AppendLine("lastCompile: unknown (no compilation recorded this editor session)");
                sb.Append($"domainReloads: {DomainReloadCount} (this editor session)");
                return sb.ToString();
            }

            if (record.InProgress)
                sb.AppendLine("status: in progress (a compile is running now)");
            else
                sb.AppendLine($"status: {(record.Succeeded ? "succeeded" : "failed")}");

            if (record.StartTicks != 0)
                sb.AppendLine($"started: {FormatLocalTime(record.StartTicks)}");
            if (record.FinishTicks != 0)
                sb.AppendLine($"finished: {FormatLocalTime(record.FinishTicks)}");

            sb.AppendLine($"errorCount: {record.Errors.Count}" +
                          (record.Errors.Count >= MAX_ERRORS ? $" (capped at {MAX_ERRORS})" : ""));

            if (record.Errors.Count > 0)
            {
                sb.AppendLine("errors:");
                for (int i = 0; i < record.Errors.Count; i++)
                {
                    sb.Append("  ");
                    sb.AppendLine(record.Errors[i]);
                }
            }

            sb.Append($"domainReloads: {DomainReloadCount} (this editor session)");
            return sb.ToString();
        }

        #endregion

        #region Private Methods — Compilation events

        private static void OnCompilationStarted(object context)
        {
            var record = new CompileRecord
            {
                HasRecord   = true,
                InProgress  = true,
                Succeeded   = false,
                StartTicks  = DateTime.UtcNow.Ticks,
                FinishTicks = 0,
                Errors      = new List<string>()
            };
            SaveRecord(record);
        }

        private static void OnAssemblyCompilationFinished(string assemblyPath, CompilerMessage[] messages)
        {
            if (messages == null || messages.Length == 0) return;

            CompileRecord record = LoadRecord();
            // If we somehow missed the start (e.g. tracker installed mid-pass), begin a
            // fresh in-progress record so errors are not silently dropped.
            if (!record.HasRecord)
            {
                record.HasRecord  = true;
                record.InProgress = true;
                record.StartTicks = DateTime.UtcNow.Ticks;
            }

            for (int i = 0; i < messages.Length && record.Errors.Count < MAX_ERRORS; i++)
            {
                CompilerMessage msg = messages[i];
                if (msg.type != CompilerMessageType.Error) continue;
                record.Errors.Add(FormatMessage(msg));
            }
            SaveRecord(record);
        }

        private static void OnCompilationFinished(object context)
        {
            CompileRecord record = LoadRecord();
            if (!record.HasRecord)
            {
                // No start seen and no errors — record a trivial success so the state
                // is not left "unknown" after an observed pass.
                record.HasRecord = true;
                record.Errors    = new List<string>();
            }

            record.InProgress  = false;
            record.Succeeded   = record.Errors.Count == 0;
            record.FinishTicks = DateTime.UtcNow.Ticks;
            SaveRecord(record);
        }

        private static string FormatMessage(CompilerMessage msg)
        {
            string file = string.IsNullOrEmpty(msg.file) ? "?" : msg.file;
            string body = msg.message ?? "";
            // Collapse to a single line so the persisted array stays tidy.
            body = body.Replace("\r", " ").Replace("\n", " ").Trim();
            return $"{file}({msg.line}): {body}";
        }

        #endregion

        #region Private Methods — Persistence (SessionState JSON blob)

        // Stored blob shape (composed by hand, parsed with SimpleJson helpers + a tiny
        // local array reader). "errors" is deliberately the LAST member so the key text
        // precedes any (escaped) error content that might resemble it.
        //   {"start":<ticks>,"finish":<ticks>,"ok":<0|1>,"inProgress":<0|1>,"errors":["...","..."]}

        private static CompileRecord LoadRecord()
        {
            var record = new CompileRecord { Errors = new List<string>() };

            string json = SessionState.GetString(KEY_STATE, "");
            if (string.IsNullOrEmpty(json)) return record; // HasRecord stays false

            record.HasRecord = true;

            long start;
            if (SimpleJson.TryGetRawValue(json, "start", out string startRaw) &&
                long.TryParse(startRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out start))
                record.StartTicks = start;

            long finish;
            if (SimpleJson.TryGetRawValue(json, "finish", out string finishRaw) &&
                long.TryParse(finishRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out finish))
                record.FinishTicks = finish;

            int ok;
            if (SimpleJson.TryGetInt(json, "ok", out ok))
                record.Succeeded = ok != 0;

            int inProgress;
            if (SimpleJson.TryGetInt(json, "inProgress", out inProgress))
                record.InProgress = inProgress != 0;

            record.Errors = ReadErrorArray(json);
            return record;
        }

        private static void SaveRecord(CompileRecord record)
        {
            var sb = new StringBuilder();
            sb.Append('{');
            sb.Append("\"start\":").Append(record.StartTicks.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"finish\":").Append(record.FinishTicks.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"ok\":").Append(record.Succeeded ? "1" : "0");
            sb.Append(",\"inProgress\":").Append(record.InProgress ? "1" : "0");
            sb.Append(",\"errors\":[");
            if (record.Errors != null)
            {
                for (int i = 0; i < record.Errors.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('"').Append(SimpleJson.EscapeString(record.Errors[i])).Append('"');
                }
            }
            sb.Append("]}");
            SessionState.SetString(KEY_STATE, sb.ToString());
        }

        /// <summary>
        /// Minimal reader for the top-level "errors" string array. Self-contained (the
        /// generic array parsing in SimpleJson is private) and unescapes the handful of
        /// sequences we emit in <see cref="SimpleJson.EscapeString"/>.
        /// </summary>
        private static List<string> ReadErrorArray(string json)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(json)) return list;

            int key = json.IndexOf("\"errors\"", StringComparison.Ordinal);
            if (key < 0) return list;

            int i = json.IndexOf('[', key);
            if (i < 0) return list;
            i++; // step past '['

            while (i < json.Length)
            {
                while (i < json.Length && (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
                if (i >= json.Length || json[i] == ']') break;
                if (json[i] != '"') break; // malformed — stop cleanly

                i++; // step past opening quote
                var sb = new StringBuilder();
                while (i < json.Length)
                {
                    char c = json[i];
                    if (c == '\\' && i + 1 < json.Length)
                    {
                        char n = json[i + 1];
                        switch (n)
                        {
                            case '"':  sb.Append('"');  break;
                            case '\\': sb.Append('\\'); break;
                            case 'n':  sb.Append('\n'); break;
                            case 'r':  sb.Append('\r'); break;
                            case 't':  sb.Append('\t'); break;
                            case 'b':  sb.Append('\b'); break;
                            case 'f':  sb.Append('\f'); break;
                            default:   sb.Append(n);    break;
                        }
                        i += 2;
                        continue;
                    }
                    if (c == '"') { i++; break; } // closing quote
                    sb.Append(c);
                    i++;
                }
                list.Add(sb.ToString());
            }
            return list;
        }

        private static string FormatLocalTime(long utcTicks)
        {
            if (utcTicks == 0) return "unknown";
            return new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss");
        }

        #endregion

        #region Private — Record struct

        private struct CompileRecord
        {
            public bool          HasRecord;
            public bool          InProgress;
            public bool          Succeeded;
            public long          StartTicks;
            public long          FinishTicks;
            public List<string>  Errors;
        }

        #endregion
    }
}
