using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 126-A tutorial rules: eight steps in order, the first not done shows; a later chain step (hire → sale) done skips the ones before
    /// it, building and the first raid stand alone; each step has a text and maybe a menu button; the progress goes into the save and back,
    /// and a broken save part is refused. (튜토리얼 규칙 테스트: 순서·건너뛰기·문장·저장)
    /// </summary>
    public class TutorialTests
    {
        private static int Bits(params TutorialStep[] steps)
        {
            int mask = 0;
            foreach (TutorialStep s in steps)
            {
                mask |= TutorialRules.Bit(s);
            }
            return mask;
        }

        [Test]
        public void Steps_ShowInOrder_TheFirstNotDone()
        {
            Assert.IsTrue(TutorialRules.TryCurrent(0, out TutorialStep step));
            Assert.AreEqual(TutorialStep.HireMiner, step, "a new game starts by hiring");
            Assert.AreEqual("1 / 8", TutorialRules.Counter(step));
            Assert.IsTrue(TutorialRules.TryCurrent(Bits(TutorialStep.HireMiner), out step));
            Assert.AreEqual(TutorialStep.AssignMiner, step);
            Assert.IsFalse(TutorialRules.TryCurrent(TutorialRules.AllDone, out _), "all done: nothing to show");
            Assert.AreEqual("8 / 8", TutorialRules.Counter(TutorialStep.FirstRaid));
        }

        [Test]
        public void ALaterChainStep_SkipsTheOnesBefore_BuildingAndRaid_StandAlone()
        {
            Assert.AreEqual(Bits(TutorialStep.HireMiner, TutorialStep.AssignMiner, TutorialStep.FirstOre, TutorialStep.FirstHaul, TutorialStep.FirstGold),
                TutorialRules.WithChain(Bits(TutorialStep.FirstGold)), "gold made means hired, assigned, mined and hauled");
            Assert.IsTrue(TutorialRules.TryCurrent(Bits(TutorialStep.FirstGold), out TutorialStep step));
            Assert.AreEqual(TutorialStep.FirstSale, step);

            Assert.AreEqual(Bits(TutorialStep.FirstBuilding), TutorialRules.WithChain(Bits(TutorialStep.FirstBuilding)), "a building does not skip the chain");
            Assert.IsTrue(TutorialRules.TryCurrent(Bits(TutorialStep.FirstBuilding, TutorialStep.FirstRaid), out step));
            Assert.AreEqual(TutorialStep.HireMiner, step);
            Assert.IsTrue(TutorialRules.TryCurrent(Bits(TutorialStep.FirstSale), out step));
            Assert.AreEqual(TutorialStep.FirstBuilding, step, "after the sale: build");
        }

        [Test]
        public void EveryStep_HasAText_AndTheRightButtonGlows()
        {
            for (int i = 0; i < TutorialRules.StepCount; i++)
            {
                string text = TutorialRules.Text((TutorialStep)i);
                Assert.IsFalse(string.IsNullOrEmpty(text));
                Assert.LessOrEqual(text.Length, 110, (TutorialStep)i + " fits the box in two or three lines");
            }
            Assert.AreEqual(TutorialTarget.Hire, TutorialRules.Target(TutorialStep.HireMiner));
            Assert.AreEqual(TutorialTarget.Shop, TutorialRules.Target(TutorialStep.FirstHaul));
            Assert.AreEqual(TutorialTarget.Build, TutorialRules.Target(TutorialStep.FirstBuilding));
            Assert.AreEqual(TutorialTarget.None, TutorialRules.Target(TutorialStep.AssignMiner), "the vein is on the map, not a menu button");
            Assert.AreEqual("Tutorial: On", TutorialRules.ButtonLabel(0, false));
            Assert.AreEqual("Tutorial: Off", TutorialRules.ButtonLabel(0, true));
            Assert.AreEqual("Tutorial: Done", TutorialRules.ButtonLabel(TutorialRules.AllDone, false));
        }

        [Test]
        public void Progress_Marks_Closes_AndGoesIntoTheSaveAndBack()
        {
            var progress = new TutorialProgress();
            int changes = 0;
            progress.Changed += () => changes++;
            Assert.AreEqual("tutorial.progress", progress.SaveKey);
            Assert.IsTrue(progress.Mark(TutorialStep.FirstOre));
            Assert.IsFalse(progress.Mark(TutorialStep.HireMiner), "already done by the chain");
            Assert.AreEqual(Bits(TutorialStep.HireMiner, TutorialStep.AssignMiner, TutorialStep.FirstOre), progress.Done);
            progress.SetClosed(true);
            Assert.AreEqual(2, changes);

            string json = progress.CaptureJson();
            var loaded = new TutorialProgress();
            Assert.IsTrue(loaded.TryValidateJson(json, progress.SaveDataVersion, out string error), error);
            loaded.RestoreJson(json, progress.SaveDataVersion);
            Assert.AreEqual(progress.Done, loaded.Done);
            Assert.IsTrue(loaded.Closed);
            Assert.IsFalse(loaded.Finished);

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.Done, "a new game starts the tutorial again");
            Assert.IsFalse(loaded.Closed);

            Assert.IsFalse(loaded.TryValidateJson("{\"done\":9999,\"closed\":false}", 1, out _), "steps out of range");
            Assert.IsFalse(loaded.TryValidateJson("{\"done\":-1}", 1, out _));
            Assert.IsFalse(loaded.TryValidateJson("not json", 1, out _));
            Assert.IsFalse(loaded.TryValidateJson(json, 2, out _), "an unknown version");
        }
    }
}
