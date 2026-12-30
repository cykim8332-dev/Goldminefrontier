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
        [TearDown]
        public void English() => LanguageSettings.Set(GameLanguage.English);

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
