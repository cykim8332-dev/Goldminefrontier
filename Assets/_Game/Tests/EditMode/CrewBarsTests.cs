using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 122-A: the bars of the worker windows — fatigue colour from the game's own rules (green, yellow from where work slows
    /// down, red from where the miner rests), the experience bar to the next +1 skill ("Max" once growth is done), and the shared
    /// bar part (clamps, colours from the theme).
    /// (광부 화면 막대: 피로도 색 경계, 경험치 막대, 공통 막대 부품)
    /// </summary>
    public class CrewBarsTests
    {
        // the developer's numbers: rest at 80, back to work at 20, slower from 50
        private static readonly FatigueRules Fatigue = new FatigueRules(80, 20, 240, 60, 50, 30);

        // 1,000 XP for +1 skill, at most +20
        private static readonly GrowthRules Growth = new GrowthRules(10, 1000, 20, 70, 50, 200);

        [Test]
        public void FatigueColour_ChangesAtTheRulePoints()
        {
            Assert.AreEqual(UiColorRole.Money, CrewFormat.FatigueColor(0, Fatigue), "fresh: green");
            Assert.AreEqual(UiColorRole.Money, CrewFormat.FatigueColor(49, Fatigue), "still full speed");
            Assert.AreEqual(UiColorRole.Gold, CrewFormat.FatigueColor(50, Fatigue), "work slows down: yellow");
            Assert.AreEqual(UiColorRole.Gold, CrewFormat.FatigueColor(79, Fatigue));
            Assert.AreEqual(UiColorRole.Danger, CrewFormat.FatigueColor(80, Fatigue), "goes to rest: red");
            Assert.AreEqual(UiColorRole.Danger, CrewFormat.FatigueColor(100, Fatigue));
            Assert.AreEqual(UiColorRole.Money, CrewFormat.FatigueColor(90, default), "no rules: green");
        }

        [Test]
        public void FatigueColour_FollowsTheRulesCard()
        {
            var card = AssetDatabase.LoadAssetAtPath<Data.WorkerRulesDefinition>("Assets/_Game/Data/Configs/Workers/WorkerRules_Default.asset");
            Assert.IsNotNull(card);
            Assert.AreEqual(UiColorRole.Gold, CrewFormat.FatigueColor(card.SlowdownFromFatigue, Fatigue), "the card and these rules agree");
            Assert.AreEqual(UiColorRole.Danger, CrewFormat.FatigueColor(card.RestAtFatigue, Fatigue));
        }

        [Test]
        public void FatigueFill_IsPercentOfFull()
        {
            Assert.AreEqual(0f, CrewFormat.FatigueFill(0));
            Assert.AreEqual(0.55f, CrewFormat.FatigueFill(55), 1e-5f);
            Assert.AreEqual(1f, CrewFormat.FatigueFill(150), "never past full");
            Assert.AreEqual(0f, CrewFormat.FatigueFill(-5));
        }

        [Test]
        public void ExperienceBar_ShowsTheWayToTheNextSkillPoint()
        {
            Assert.AreEqual(0.25f, CrewFormat.ExperienceFill(Growth, 30, 250), 1e-5f);
            Assert.AreEqual(0.7f, CrewFormat.ExperienceFill(Growth, 30, 1700), 1e-5f, "after one point the bar starts again");
            Assert.AreEqual("XP 250 · 750 to +1 SKL", CrewFormat.ExperienceProgressText(Growth, 30, 250));
            Assert.AreEqual("XP 1,700 · 300 to +1 SKL", CrewFormat.ExperienceProgressText(Growth, 30, 1700));
            Assert.IsFalse(CrewFormat.IsGrowthDone(Growth, 30, 19_999));
        }

        [Test]
        public void ExperienceBar_IsFullAndSaysMax_OnceGrowthIsDone()
        {
            Assert.IsTrue(CrewFormat.IsGrowthDone(Growth, 30, 20_000), "+20 reached");
            Assert.AreEqual(1f, CrewFormat.ExperienceFill(Growth, 30, 25_500));
            Assert.AreEqual("XP 25,500 · Max", CrewFormat.ExperienceProgressText(Growth, 30, 25_500));
            Assert.IsTrue(CrewFormat.IsGrowthDone(Growth, 95, 5_000), "skill 100 is the top even below +20");
            Assert.IsFalse(CrewFormat.IsGrowthDone(Growth, 95, 4_999));
        }

        [Test]
        public void StatBarText_NamesTheStat()
        {
            Assert.AreEqual("STR 62", CrewFormat.StatBarText(0, 62));
            Assert.AreEqual("TEC 5", CrewFormat.StatBarText(3, 5));
        }

        [Test]
        public void Bar_ClampsAndTakesThemeColours()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/_Game/UI/Theme/UiTheme.asset");
            Assert.IsNotNull(theme);
            var go = new GameObject("bar", typeof(RectTransform), typeof(Image), typeof(UiBar));
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(go.transform, false);
            try
            {
                var bar = go.GetComponent<UiBar>();
                bar.Set(theme, (RectTransform)fill.transform, null, UiColorRole.Accent);
                Assert.AreEqual(theme.ColorOf(UiColorRole.Secondary), go.GetComponent<Image>().color, "grey track");

                bar.Show(0.4f, UiColorRole.Danger);
                Assert.AreEqual(0.4f, ((RectTransform)fill.transform).anchorMax.x, 1e-5f);
                Assert.AreEqual(theme.ColorOf(UiColorRole.Danger), fill.GetComponent<Image>().color);

                bar.Show(1.7f, UiColorRole.Money);
                Assert.AreEqual(1f, bar.Fraction, "never past full");
                bar.Show(-1f, UiColorRole.Money);
                Assert.AreEqual(0f, bar.Fraction);
                bar.Show(float.NaN, UiColorRole.Money);
                Assert.AreEqual(0f, bar.Fraction);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
