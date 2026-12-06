using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// Turns the state of all <see cref="ISaveable"/> systems into one save text and back.
    /// Restore is all-or-nothing: every section is validated before any system is changed.
    /// File reading/writing, temp files and autosave come later (STEP 108).
    /// (모든 저장 대상을 하나의 저장 텍스트로 묶고 되돌린다. 하나라도 문제면 아무것도 바꾸지 않는다)
    /// </summary>
    public static class SaveGameSerializer
    {
        /// <summary>Current outer file layout version. Increase only when SaveFileData itself changes.</summary>
        public const int CurrentFormatVersion = 1;

        private static readonly Regex KeyPattern = new Regex(@"^[a-z0-9]+(\.[a-z0-9_]+)+$");

        /// <summary>Builds the save text. Fails (returns null) on invalid or duplicate save keys.</summary>
        public static string TrySerialize(IEnumerable<ISaveable> systems, out string error)
        {
            List<ISaveable> list = systems?.ToList() ?? new List<ISaveable>();
            error = CheckSystems(list);
            if (error != null)
            {
                return null;
            }

            var file = new SaveFileData
            {
                formatVersion = CurrentFormatVersion,
                gameVersion = Application.version,
                savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            };

            // Sorted by key so the same state always produces the same text (easy to compare and test).
            foreach (ISaveable system in list.OrderBy(s => s.SaveKey, StringComparer.Ordinal))
            {
                file.sections.Add(new SaveSectionData
                {
                    key = system.SaveKey,
                    version = system.SaveDataVersion,
                    json = system.CaptureJson(),
                });
            }

            return JsonUtility.ToJson(file, true);
        }

        /// <summary>Reads save text and checks the outer structure. Does not touch any system.</summary>
        public static bool TryParse(string text, out SaveFileData file, out string error)
        {
            file = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "Save data is empty.";
                return false;
            }

            SaveFileData parsed;
            try
            {
                parsed = JsonUtility.FromJson<SaveFileData>(text);
            }
            catch (ArgumentException ex)
            {
                error = "Save data is not valid JSON: " + ex.Message;
                return false;
            }

            if (parsed == null || parsed.sections == null)
            {
                error = "Save data has no sections.";
                return false;
            }
            if (parsed.formatVersion < 1)
            {
                error = "Save data has no valid format version.";
                return false;
            }
            if (parsed.formatVersion > CurrentFormatVersion)
            {
                error = "Save data was made by a newer game (format " + parsed.formatVersion +
                        ", this game reads up to " + CurrentFormatVersion + ").";
                return false;
            }

            var badSection = parsed.sections.FirstOrDefault(s => s == null || string.IsNullOrWhiteSpace(s.key));
            if (parsed.sections.Contains(null) || badSection != null)
            {
                error = "Save data contains a section without a key.";
                return false;
            }

            var duplicate = parsed.sections.GroupBy(s => s.key).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                error = "Save data contains section '" + duplicate.Key + "' twice.";
                return false;
            }

            file = parsed;
            error = null;
            return true;
        }

        /// <summary>
        /// Validates every section for every system, then applies them.
        /// Systems without a section are reset to a new game; sections without a system are ignored.
        /// Both cases are reported in <paramref name="notes"/>. On failure nothing is changed.
        /// </summary>
        public static bool TryRestore(SaveFileData file, IEnumerable<ISaveable> systems, out string error, List<string> notes = null)
        {
            List<ISaveable> list = systems?.ToList() ?? new List<ISaveable>();
            error = file == null ? "Save data is missing." : CheckSystems(list);
            if (error != null)
            {
                return false;
            }

            Dictionary<string, SaveSectionData> byKey = file.sections.ToDictionary(s => s.key);

            // Phase 1: validate everything. No system is changed yet.
            foreach (ISaveable system in list)
            {
                if (!byKey.TryGetValue(system.SaveKey, out SaveSectionData section))
                {
                    continue;
                }
                if (section.version > system.SaveDataVersion)
                {
                    error = "Section '" + section.key + "' version " + section.version +
                            " is newer than this game supports (" + system.SaveDataVersion + ").";
                    return false;
                }
                if (section.version < 1)
                {
                    error = "Section '" + section.key + "' has no valid version.";
                    return false;
                }
                if (!system.TryValidateJson(section.json, section.version, out string sectionError))
                {
                    error = "Section '" + section.key + "' is invalid: " + sectionError;
                    return false;
                }
            }

            // Phase 2: apply.
            foreach (ISaveable system in list.OrderBy(s => s.SaveKey, StringComparer.Ordinal))
            {
                if (byKey.TryGetValue(system.SaveKey, out SaveSectionData section))
                {
                    system.RestoreJson(section.json, section.version);
                }
                else
                {
                    system.ResetToNewGame();
                    notes?.Add("No saved data for '" + system.SaveKey + "'; it starts as a new game.");
                }
            }

            var known = new HashSet<string>(list.Select(s => s.SaveKey));
            foreach (SaveSectionData unknown in file.sections.Where(s => !known.Contains(s.key)))
            {
                notes?.Add("Ignored saved section '" + unknown.key + "' (no system uses it).");
            }

            error = null;
            return true;
        }

        private static string CheckSystems(List<ISaveable> list)
        {
            if (list.Any(s => s == null))
            {
                return "A saveable system entry is null.";
            }

            var badKey = list.FirstOrDefault(s => s.SaveKey == null || !KeyPattern.IsMatch(s.SaveKey));
            if (badKey != null)
            {
                return "Save key '" + badKey.SaveKey + "' must look like 'module.name' (lowercase, digits, '_').";
            }

            var duplicate = list.GroupBy(s => s.SaveKey).FirstOrDefault(g => g.Count() > 1);
            if (duplicate != null)
            {
                return "Two systems use the save key '" + duplicate.Key + "'.";
            }

            var badVersion = list.FirstOrDefault(s => s.SaveDataVersion < 1);
            if (badVersion != null)
            {
                return "Save key '" + badVersion.SaveKey + "' has version " + badVersion.SaveDataVersion + " (must be 1 or more).";
            }

            return null;
        }
    }
}
