using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using GoldMineFrontier.Editor;
using GoldMineFrontier.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 126-B Korean: the table reads pairs, notes and new lines and has no doubles; every Korean letter is in the font; the language
    /// follows the phone until the button picks one; Korean shows only when chosen and an unknown text stays English; the tutorial, the
    /// building, machine, vein and worker-type names are all translated; the top bar reads "11일차 05:23"; the Korean font is static with
    /// every letter and carries no font file. (한국어 테스트: 표·글꼴·언어 고르기·번역·위쪽 막대)
    /// </summary>
    public class LocalizationTests
    {
        // outside play mode the game keeps every text English; these tests look at the Korean lines
        [SetUp]
        public void TranslateHere() => Loc.TranslateOutsidePlayMode = true;

        [TearDown]
        public void English()
        {
            LanguageSettings.Set(GameLanguage.English);
            Loc.TranslateOutsidePlayMode = false;
        }

        private static Dictionary<string, string> Table(List<string> duplicates = null) =>
            Loc.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(LocalizationSetup.KoreanTableFile).text, duplicates);

        [Test]
        public void Table_ReadsPairs_SkipsNotes_KeepsNewLines()
        {
            var duplicates = new List<string>();
            Dictionary<string, string> table = Loc.Parse("# note\nHire\t고용\n\nbroken line\nA\\nB\t가\\n나\nHire\t고용2\n", duplicates);
            Assert.AreEqual(2, table.Count);
            Assert.AreEqual("고용2", table["Hire"], "the last one wins");
            Assert.AreEqual("가\n나", table["A\nB"]);
            CollectionAssert.AreEqual(new[] { "Hire" }, duplicates);
        }

        [Test]
        public void KoreanTable_HasNoDoubles_NoEmptyLines_AndEveryLetterIsInTheFont()
        {
            var duplicates = new List<string>();
            Dictionary<string, string> table = Table(duplicates);
            CollectionAssert.IsEmpty(duplicates, "each English text once");
            Assert.Greater(table.Count, 80);
            var letters = new HashSet<char>(LocalizationSetup.FontCharacters());
            foreach (KeyValuePair<string, string> pair in table)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Value), pair.Key);
                foreach (char c in pair.Value.Where(c => c != '\n'))
                {
                    Assert.IsTrue(letters.Contains(c), "'" + c + "' in \"" + pair.Value + "\" is in the Korean font");
                }
            }
        }

        [Test]
        public void Language_FollowsThePhone_TheButtonGoesEnglishKorean()
        {
            Assert.AreEqual(GameLanguage.Korean, LanguageSettings.FromPhone(SystemLanguage.Korean));
            Assert.AreEqual(GameLanguage.English, LanguageSettings.FromPhone(SystemLanguage.Japanese));
            Assert.AreEqual(GameLanguage.English, LanguageSettings.FromPhone(SystemLanguage.English));
            Assert.AreEqual(GameLanguage.Korean, LanguageSettings.Next(GameLanguage.English));
            Assert.AreEqual(GameLanguage.English, LanguageSettings.Next(GameLanguage.Korean));
            Assert.AreEqual("Language: English", LanguageSettings.Label(GameLanguage.English));
            Assert.AreEqual("언어: 한국어", LanguageSettings.Label(GameLanguage.Korean));
        }

        [Test]
        public void Korean_ShowsOnlyWhenChosen_AnUnknownTextStaysEnglish_AndIsRemembered()
        {
            int changes = 0;
            System.Action count = () => changes++;
            LanguageSettings.Changed += count;
            try
            {
                LanguageSettings.Set(GameLanguage.English);
                Assert.AreEqual("Hire", Loc.T("Hire"));
                LanguageSettings.Set(GameLanguage.Korean);
                Assert.AreEqual("고용", Loc.T("Hire"));
                Assert.AreEqual("Not in the table", Loc.T("Not in the table"), "never empty or broken");
                Assert.IsNull(Loc.T(null));
                LanguageSettings.Reload();
                Assert.AreEqual(GameLanguage.Korean, LanguageSettings.Language, "remembered on the phone");
                LanguageSettings.Set(GameLanguage.Korean);
                Assert.AreEqual(1, changes, "told once, only when it changed");
            }
            finally
            {
                LanguageSettings.Changed -= count;
            }
        }

        [Test]
        public void Tutorial_AndEveryName_AreTranslated()
        {
            Dictionary<string, string> table = Table();
            for (int i = 0; i < TutorialRules.StepCount; i++)
            {
                Assert.IsTrue(table.ContainsKey(TutorialRules.English((TutorialStep)i)), (TutorialStep)i + " is translated");
            }
            foreach (string text in new[] { TutorialRules.DoneText, "Tutorial: On", "Tutorial: Off", "Tutorial: Done", "Gold", "Ore" })
            {
                Assert.IsTrue(table.ContainsKey(text), text);
            }
            var names = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingDefinition t:EquipmentDefinition t:OreVeinDefinition t:WorkerTypeDefinition", new[] { "Assets/_Game/Data" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<GameDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                names.Add(definition.DisplayName);
                if (definition is WorkerTypeDefinition type)
                {
                    names.Add(type.Summary);
                }
            }
            Assert.GreaterOrEqual(names.Count, 15);
            foreach (string name in names)
            {
                Assert.IsTrue(table.ContainsKey(name), "\"" + name + "\" is translated");
            }
        }

        // Loc.T("…") / Loc.F("…") in the game code, also both texts of a "a ? "x" : "y"" choice
        private static readonly System.Text.RegularExpressions.Regex CodeText = new System.Text.RegularExpressions.Regex(
            "Loc\\.[TF]\\(\\s*(?:[^\"()]*\\?\\s*)?\"((?:[^\"\\\\]|\\\\.)*)\"(?:\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\")?");

        private static readonly System.Text.RegularExpressions.Regex Place = new System.Text.RegularExpressions.Regex("\\{(\\d+)[^}]*\\}");

        private static string Places(string text) =>
            string.Join(",", Place.Matches(text).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x));

        [Test]
        public void EverySentenceInTheCode_IsInTheTable_WithTheSameNumberPlaces()
        {
            Dictionary<string, string> table = Table();
            var missing = new List<string>();
            int found = 0;
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Game/UI", "*.cs", System.IO.SearchOption.AllDirectories))
            {
                foreach (System.Text.RegularExpressions.Match m in CodeText.Matches(System.IO.File.ReadAllText(file)))
                {
                    for (int g = 1; g <= 2; g++)
                    {
                        if (!m.Groups[g].Success)
                        {
                            continue;
                        }
                        found++;
                        string english = m.Groups[g].Value.Replace("\\n", "\n").Replace("\\\"", "\"");
                        if (!table.ContainsKey(english))
                        {
                            missing.Add(System.IO.Path.GetFileName(file) + ": " + english);
                        }
                    }
                }
            }
            Assert.Greater(found, 140, "the windows' sentences");
            Assert.IsEmpty(missing, "not in the Korean table:\n" + string.Join("\n", missing));
            foreach (KeyValuePair<string, string> pair in table)
            {
                Assert.AreEqual(Places(pair.Key), Places(pair.Value), "the same {0} places in \"" + pair.Key + "\"");
            }
        }

        [Test]
        public void FixedWordsAndStates_UsedByTheWindows_AreInTheTable()
        {
            Dictionary<string, string> table = Table();
            var words = new List<string>
            {
                CrewFormat.UnpaidMark, EquipmentInfoFormat.LoadLabel, EquipmentInfoFormat.WorkLabel, EquipmentInfoFormat.None,
                EquipmentInfoFormat.TestDrive, EquipmentInfoFormat.StopDrive, EquipmentInfoFormat.NeedsOperator, EquipmentInfoFormat.HopperFull,
                EquipmentInfoFormat.VehicleAhead, EquipmentInfoFormat.StuckRecovering, EquipmentInfoFormat.AutoHaulProblem,
                EquipmentInfoFormat.Refuel, EquipmentInfoFormat.TankFull, EquipmentInfoFormat.FuelTankEmpty, EquipmentInfoFormat.Repair,
                ExcavatorFormat.OperatorWalking, OperatorFormat.Pick, OperatorFormat.Change, OperatorFormat.None,
                UpgradeFormat.MaxText, UpgradeFormat.NoneText, UpgradeFormat.NotWorkingText, BuildFormat.MoveButtonText,
                "Loading spot", "Unloading spot", "Mining", "Hauling", "Crushing", "Gold plant", "{0}h {1:00}m", "{0}m",
            };
            words.AddRange(System.Enum.GetNames(typeof(GoldMineFrontier.Workers.MinerActivity)));
            words.AddRange(System.Enum.GetNames(typeof(GoldMineFrontier.Vehicles.EquipmentWorkState)).Where(n => n != "OutOfFuel"));
            words.AddRange(System.Enum.GetNames(typeof(EffectQuality)));
            foreach (string word in words)
            {
                Assert.IsTrue(table.ContainsKey(word), "\"" + word + "\" is translated");
            }
        }

        [Test]
        public void WindowSentences_ReadKorean_WithTheNumbersInTheirPlace()
        {
            Assert.AreEqual("Workers 2 / 8", HireFormat.WorkerCountText(2, 8));
            Assert.AreEqual("New list in 5h 07m", HireFormat.NextListText(2, 1440 - 307));
            Assert.AreEqual("2nd", EquipmentInfoFormat.Ordinal(2));
            Assert.AreEqual("Mining Test Vein A", CrewFormat.JobName("Mining Test Vein A"));
            LanguageSettings.Set(GameLanguage.Korean);
            Assert.AreEqual("일꾼 2 / 8", HireFormat.WorkerCountText(2, 8));
            Assert.AreEqual("새 명단까지 5시간 07분", HireFormat.NextListText(2, 1440 - 307));
            Assert.AreEqual("새 명단까지 7분", HireFormat.NextListText(2, 1440 - 7));
            Assert.AreEqual("2번째", EquipmentInfoFormat.Ordinal(2));
            Assert.AreEqual("시험 광맥 A 채굴", CrewFormat.JobName("Mining Test Vein A"));
            Assert.AreEqual("기본 덤프트럭 운전", CrewFormat.JobName("Driving Basic Dump Truck"));
            Assert.AreEqual("자동 운반: 켬", EquipmentInfoFormat.AutoHaulText(true));
            Assert.AreEqual("효과: 높음", EffectRules.Label(EffectQuality.High));
            Assert.AreEqual("효과음: 100%", AudioRules.SoundLabel(100));
            Assert.AreEqual("크기 4 x 3칸", Loc.F("Size {0} x {1} cells", 4, 3));
        }

        [Test]
        public void BuildingVeinAndRaidSentences_ReadKorean_WithTheNumbersInTheirPlace()
        {
            // STEP 126-B2-b
            Assert.AreEqual("Guards 2 / 4", GuardFormat.CountText(2, 4));
            Assert.AreEqual("Raid incoming from the south!", RaidFormat.WarningText(GoldMineFrontier.Raid.RaidSide.South));
            LanguageSettings.Set(GameLanguage.Korean);
            Assert.AreEqual("경비원 2 / 4", GuardFormat.CountText(2, 4));
            Assert.AreEqual("초소 주변 7.5 m", GuardFormat.ZoneText(7.5f));
            Assert.AreEqual("남쪽에서 습격이 옵니다!", RaidFormat.WarningText(GoldMineFrontier.Raid.RaidSide.South));
            Assert.AreEqual("문: 도둑이 15분 걸림", RaidFormat.DoorText(false, 15));
            Assert.AreEqual("파쇄기: 켬", CrusherFormat.CrusherSwitchText(true));
            Assert.AreEqual("운송 요청 (2)", CrusherFormat.RequestsTitle(2));
            Assert.AreEqual("처리장: 끔", GoldPlantFormat.SwitchText(false));
            Assert.AreEqual("다시 시작", VeinInfoFormat.StopButtonText(true));
            Assert.AreEqual("정지됨", Loc.T(VeinInfoFormat.StatusText(true, false)));
        }

        [Test]
        public void OutsidePlayMode_TextsStayEnglish_SoNoKoreanGoesIntoTheScene()
        {
            LanguageSettings.Set(GameLanguage.Korean);
            Loc.TranslateOutsidePlayMode = false;
            Assert.AreEqual("Hire", Loc.T("Hire"), "editor setup menus write English");
            Assert.AreEqual("Sound: 100%", AudioRules.SoundLabel(100));
            Assert.IsFalse(Loc.Translating);
        }

        [Test]
        public void TopBar_ReadsKorean_WhenKoreanIsChosen()
        {
            long minutes = 10 * 1440 + 5 * 60 + 23;
            Assert.AreEqual("Day 11 05:23", HudFormat.TimeText(minutes));
            Assert.AreEqual("Gold 1.00 g", HudFormat.GoldText(1000));
            Assert.AreEqual("+1.00 g today", HudFormat.TodayGoldText(1000));
            Assert.AreEqual("Ore 12.35 / 200 t", HudFormat.OreText(12_350, 200_000));
            LanguageSettings.Set(GameLanguage.Korean);
            Assert.AreEqual("11일차 05:23", HudFormat.TimeText(minutes));
            Assert.AreEqual("금 1.00 g", HudFormat.GoldText(1000));
            Assert.AreEqual("오늘 +1.00 g", HudFormat.TodayGoldText(1000));
            Assert.AreEqual("광석 12.35 / 200 t", HudFormat.OreText(12_350, 200_000));
            Assert.AreEqual("튜토리얼: 켬", TutorialRules.ButtonLabel(0, false));
            Assert.AreEqual("고용을 눌러 첫 광부를 고용하세요.", TutorialRules.Text(TutorialStep.HireMiner));
        }

        [Test]
        public void KoreanFont_IsStatic_HasEveryLetter_AndCarriesNoFontFile()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiThemeSetup.BodyFontPath);
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, "drawn once in the editor");
            Assert.IsNull(font.sourceFontFile, "the font file does not go into the app");
            string letters = LocalizationSetup.FontCharacters();
            Assert.AreEqual(95 + 13 + 2350, letters.Length, "ASCII, 13 signs and the 2,350 common Hangul");
            Assert.IsTrue(font.HasCharacters(letters, out List<char> missing), "missing: " + (missing != null ? new string(missing.ToArray()) : ""));
            Assert.AreEqual(1, font.atlasTextures.Length, "one 2048 × 2048 picture");
        }
    }
}
