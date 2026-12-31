using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the crew screen (STEP 059, English — the font has no Korean yet). Stats, mining and salary use <see cref="HireFormat"/>.
    /// (광부 목록 화면 글자)
    /// </summary>
    public static class CrewFormat
    {
        public const string Title = "Crew";
        public const string OpenButton = "Crew";
        public const string FireButton = "Fire";
        public const string ConfirmYes = "Fire";
        public const string ConfirmNo = "Cancel";
        public const string EmptyList = "No workers yet.\nHire some with the Hire button.";
        public const string NoSelection = "Select a worker";

        /// <summary>"Payroll $170 / day" (all daily salaries).</summary>
        public static string PayrollText(long totalDailySalary) => Loc.F("Payroll {0} / day", Money.Format(totalDailySalary));

        /// <summary>Red color for unpaid wages (rich text).</summary>
        public const string UnpaidColor = "#F06A5A";

        public const string UnpaidMark = "Unpaid";

        /// <summary>"Payroll $170 / day", with " · Owed $120" in red when wages are owed (STEP 060).</summary>
        public static string PayrollText(long totalDailySalary, long owed)
        {
            string text = PayrollText(totalDailySalary);
            return owed > 0 ? text + "  <color=" + UnpaidColor + ">" + Loc.F("Owed {0}", Money.Format(owed)) + "</color>" : text;
        }

        /// <summary>"Next pay in 5h 07m": game time until the next midnight, when wages are paid (STEP 060).</summary>
        public static string NextPayText(long totalMinutes)
        {
            long minutes = GameClock.MinutesPerDay - (totalMinutes % GameClock.MinutesPerDay + GameClock.MinutesPerDay) % GameClock.MinutesPerDay;
            return Loc.F("Next pay in {0}", Loc.HoursMinutes(minutes));
        }

        /// <summary>The unpaid line on the details: "Unpaid: $89 owed. Not working until paid." or empty.</summary>
        public static string OwedText(long owed) => owed > 0 ? Loc.F("Unpaid: {0} owed. Not working until paid.", Money.Format(owed)) : "";

        /// <summary>The payday notice, or null when there was nobody to pay.</summary>
        public static string PaidNotice(PayrollPaidEvent e)
        {
            if (e.UnpaidWorkers > 0)
            {
                return Loc.F(e.UnpaidWorkers == 1 ? "Not enough money for wages: {0} worker unpaid, {1} owed" : "Not enough money for wages: {0} workers unpaid, {1} owed",
                    e.UnpaidWorkers, Money.Format(e.OwedTotal));
            }
            return e.PaidTotal > 0 ? Loc.F("Paid wages {0}", Money.Format(e.PaidTotal)) : null;
        }

        /// <summary>"XP 1,250".</summary>
        public static string ExperienceText(long experience) => Loc.F("XP {0:N0}", experience);

        /// <summary>A miner's personal mined record (STEP 067): "Mined 12.34 t".</summary>
        public static string MinedText(long kilograms) => Loc.F("Mined {0}", ResourceUnits.Format(ResourceType.RawOre, kilograms < 0 ? 0 : kilograms));

        /// <summary>"Fatigue 35%".</summary>
        public static string FatigueText(int fatigue) => Loc.F("Fatigue {0}%", fatigue);

        /// <summary>"Job: Mining Test Vein A" or "Job: Idle".</summary>
        public static string JobText(string job) => Loc.F("Job: {0}", string.IsNullOrEmpty(job) ? Loc.T("None") : JobName(job));

        /// <summary>
        /// A job as the game describes it ("Mining Test Vein A", "Driving Basic Dump Truck") in the chosen language (STEP 126-B): the
        /// workers module writes it in English, so the screen translates the two known forms and the vein or machine name.
        /// </summary>
        public static string JobName(string job)
        {
            if (string.IsNullOrEmpty(job))
            {
                return job;
            }
            if (job.StartsWith("Mining ", System.StringComparison.Ordinal))
            {
                return Loc.F("Mining {0}", Loc.T(job.Substring("Mining ".Length)));
            }
            if (job.StartsWith("Driving ", System.StringComparison.Ordinal))
            {
                return Loc.F("Driving {0}", Loc.T(job.Substring("Driving ".Length)));
            }
            return Loc.T(job);
        }

        /// <summary>What a miner is doing, one word (STEP 063): Idle, Moving, Mining, Driving, Resting, Finishing.</summary>
        public static string ActivityText(MinerActivity activity) => Loc.T(activity.ToString());

        /// <summary>Status line in the details (STEP 063): "Status: Mining".</summary>
        public static string StatusText(MinerActivity activity) => Loc.F("Status: {0}", ActivityText(activity));

        /// <summary>Color of a status (STEP 063): work states warm, resting green, moving blue, idle gray.</summary>
        public static UnityEngine.Color ActivityColor(MinerActivity activity)
        {
            switch (activity)
            {
                case MinerActivity.Moving: return new UnityEngine.Color(0.55f, 0.78f, 0.95f, 1f);
                case MinerActivity.Mining: return new UnityEngine.Color(0.95f, 0.78f, 0.30f, 1f);
                case MinerActivity.Driving: return new UnityEngine.Color(0.95f, 0.60f, 0.30f, 1f);
                case MinerActivity.Resting: return new UnityEngine.Color(0.55f, 0.88f, 0.55f, 1f);
                case MinerActivity.Finishing: return new UnityEngine.Color(0.85f, 0.85f, 0.70f, 1f);
                default: return new UnityEngine.Color(0.70f, 0.72f, 0.75f, 1f);
            }
        }

        /// <summary>Sort button labels (STEP 122), in <see cref="CrewSortKey"/> order after Hired.</summary>
        public const string SortLabel = "Sort";
        public const string SortMining = "Mining";
        public const string SortWage = "Wage";
        public const string SortFatigue = "Fatigue";

        /// <summary>Short stat names on the bars, 0 strength, 1 endurance, 2 skill, 3 technique.</summary>
        public static readonly string[] StatNames = { "STR", "END", "SKL", "TEC" };

        /// <summary>"STR 62" over a small stat bar in the crew list (STEP 122).</summary>
        public static string StatBarText(int index, int value) => Loc.T(StatNames[index]) + " " + value;

        /// <summary>
        /// The fatigue bar colour (STEP 122, from the game's own rules): green while working at full speed, yellow from the point
        /// where work slows down (<see cref="FatigueRules.SlowdownFrom"/>), red from the point where the miner goes to rest
        /// (<see cref="FatigueRules.RestAt"/>). Green for invalid rules.
        /// </summary>
        public static UiColorRole FatigueColor(int fatigue, FatigueRules rules)
        {
            if (!rules.IsValid)
            {
                return UiColorRole.Money;
            }
            if (fatigue >= rules.RestAt)
            {
                return UiColorRole.Danger;
            }
            return fatigue >= rules.SlowdownFrom ? UiColorRole.Gold : UiColorRole.Money;
        }

        /// <summary>Fatigue as a bar fraction (0..1).</summary>
        public static float FatigueFill(int fatigue) => UnityEngine.Mathf.Clamp01(fatigue / (float)WorkerRoster.MaxFatigue);

        /// <summary>
        /// True when experience can no longer raise the skill: it has grown the most allowed above the hiring skill, or reached 100.
        /// Also true for invalid rules (no growth).
        /// </summary>
        public static bool IsGrowthDone(GrowthRules rules, int startSkill, long experience)
        {
            int skill = rules.SkillFor(startSkill, experience);
            return skill < 0 || skill >= System.Math.Min(WorkerStats.Max, startSkill + rules.MaxSkillGrowth);
        }

        /// <summary>The experience bar (STEP 122): how far to the next +1 skill (0..1), full once growth is done.</summary>
        public static float ExperienceFill(GrowthRules rules, int startSkill, long experience)
        {
            if (IsGrowthDone(rules, startSkill, experience))
            {
                return 1f;
            }
            return (experience % rules.ExperiencePerSkillPoint) / (float)rules.ExperiencePerSkillPoint;
        }

        /// <summary>"XP 1,250 · 750 to +1 SKL", or "XP 21,000 · Max" once growth is done.</summary>
        public static string ExperienceProgressText(GrowthRules rules, int startSkill, long experience)
        {
            if (IsGrowthDone(rules, startSkill, experience))
            {
                return Loc.F("{0} · Max", ExperienceText(experience));
            }
            long left = rules.ExperiencePerSkillPoint - experience % rules.ExperiencePerSkillPoint;
            return Loc.F("{0} · {1:N0} to +1 SKL", ExperienceText(experience), left);
        }

        /// <summary>The question in the confirm window.</summary>
        public static string ConfirmText(string name, string job)
        {
            string text = Loc.F("Fire {0}?\nThe hire cost is not paid back.", name);
            return string.IsNullOrEmpty(job) ? text : text + "\n" + Loc.F("They will stop: {0}.", JobName(job));
        }

        /// <summary>The message after confirming.</summary>
        public static string ResultText(DismissResult result, string name)
        {
            switch (result)
            {
                case DismissResult.Success: return Loc.F("{0} has left the mine.", name);
                case DismissResult.UnknownWorker: return Loc.T("That worker is no longer hired.");
                default: return Loc.F("Could not fire {0} ({1}).", name, result);
            }
        }
    }
}
