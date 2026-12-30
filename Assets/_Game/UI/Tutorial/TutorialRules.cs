namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Tutorial rules (STEP 126-A, developer decisions): eight steps shown one at a time, the first one not done yet; steps 1–6 are one chain
    /// (hire → assign → ore → haul → gold → sale), so a later chain step done means the earlier ones are done too (an old save skips what it
    /// already did); building and the first raid stand on their own. Plain C# for EditMode tests. (튜토리얼 규칙: 순서·건너뛰기·문장·버튼)
    /// </summary>
    public static class TutorialRules
    {
        public const int StepCount = 8;

        /// <summary>The bits of every step.</summary>
        public const int AllDone = (1 << StepCount) - 1;

        /// <summary>Seconds the "Done!" line shows before the next step.</summary>
        public const float DoneSeconds = 1.5f;

        public static int Bit(TutorialStep step) => 1 << (int)step;

        public static bool IsDone(int mask, TutorialStep step) => (mask & Bit(step)) != 0;

        /// <summary>The mask with the chain filled in: a chain step (1–6) done marks every chain step before it.</summary>
        public static int WithChain(int mask)
        {
            mask &= AllDone;
            for (int i = (int)TutorialStep.FirstSale; i > 0; i--)
            {
                if ((mask & (1 << i)) != 0)
                {
                    mask |= (1 << i) - 1;
                    break;
                }
            }
            return mask;
        }

        /// <summary>The step to show: the first one not done, or false when all are done.</summary>
        public static bool TryCurrent(int mask, out TutorialStep step)
        {
            mask = WithChain(mask);
            for (int i = 0; i < StepCount; i++)
            {
                if ((mask & (1 << i)) == 0)
                {
                    step = (TutorialStep)i;
                    return true;
                }
            }
            step = TutorialStep.FirstRaid;
            return false;
        }

        /// <summary>"1 / 8".</summary>
        public static string Counter(TutorialStep step) => ((int)step + 1) + " / " + StepCount;

        public static string Text(TutorialStep step) => Loc.T(English(step));

        /// <summary>The step's text in English (the key of the Korean table).</summary>
        public static string English(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.HireMiner: return "Tap Hire and hire your first miner.";
                case TutorialStep.AssignMiner: return "Tap a rock vein, then Assign to send a miner to dig there.";
                case TutorialStep.FirstOre: return "Your miners are digging. Wait for the first ore.";
                case TutorialStep.FirstHaul: return "Buy a truck in the Shop. Tap it, Pick a driver, then turn Auto haul on.";
                case TutorialStep.FirstGold: return "The truck takes ore to the crusher, and the gold plant makes gold. Wait for the first gold.";
                case TutorialStep.FirstSale: return "Tap the gold vault and sell your gold.";
                case TutorialStep.FirstBuilding: return "Tap Build and put up a new building.";
                default: return "Thieves will come for your gold. Hire guards at a guard post (Build one if you have none).";
            }
        }

        public static TutorialTarget Target(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.HireMiner: return TutorialTarget.Hire;
                case TutorialStep.FirstHaul: return TutorialTarget.Shop;
                case TutorialStep.FirstBuilding: return TutorialTarget.Build;
                default: return TutorialTarget.None;
            }
        }

        public const string DoneText = "Done!";

        /// <summary>The Stats window button: "Tutorial: On", "Tutorial: Off" or "Tutorial: Done".</summary>
        public static string ButtonLabel(int mask, bool closed) => Loc.T(
            !TryCurrent(mask, out _) ? "Tutorial: Done" : closed ? "Tutorial: Off" : "Tutorial: On");
    }
}
