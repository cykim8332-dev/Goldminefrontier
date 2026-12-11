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
        public static string PayrollText(long totalDailySalary) => "Payroll " + Money.Format(totalDailySalary) + " / day";

        /// <summary>Red color for unpaid wages (rich text).</summary>
        public const string UnpaidColor = "#F06A5A";

        public const string UnpaidMark = "Unpaid";

        /// <summary>"Payroll $170 / day", with " · Owed $120" in red when wages are owed (STEP 060).</summary>
        public static string PayrollText(long totalDailySalary, long owed)
        {
            string text = PayrollText(totalDailySalary);
            return owed > 0 ? text + "  <color=" + UnpaidColor + ">Owed " + Money.Format(owed) + "</color>" : text;
        }

        /// <summary>"Next pay in 5h 07m": game time until the next midnight, when wages are paid (STEP 060).</summary>
        public static string NextPayText(long totalMinutes)
        {
            long minutes = GameClock.MinutesPerDay - (totalMinutes % GameClock.MinutesPerDay + GameClock.MinutesPerDay) % GameClock.MinutesPerDay;
            long hours = minutes / GameClock.MinutesPerHour;
            long rest = minutes % GameClock.MinutesPerHour;
            return "Next pay in " + (hours > 0 ? hours + "h " + rest.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + "m" : rest + "m");
        }

        /// <summary>The unpaid line on the details: "Unpaid: $89 owed. Not working until paid." or empty.</summary>
        public static string OwedText(long owed) => owed > 0 ? "Unpaid: " + Money.Format(owed) + " owed. Not working until paid." : "";

        /// <summary>The payday notice, or null when there was nobody to pay.</summary>
        public static string PaidNotice(PayrollPaidEvent e)
        {
            if (e.UnpaidWorkers > 0)
            {
                return "Not enough money for wages: " + e.UnpaidWorkers + (e.UnpaidWorkers == 1 ? " worker" : " workers") + " unpaid, " + Money.Format(e.OwedTotal) + " owed";
            }
            return e.PaidTotal > 0 ? "Paid wages " + Money.Format(e.PaidTotal) : null;
        }

        /// <summary>"XP 1,250".</summary>
        public static string ExperienceText(long experience) => "XP " + experience.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>A miner's personal mined record (STEP 067): "Mined 12.34 t".</summary>
        public static string MinedText(long kilograms) => "Mined " + ResourceUnits.Format(ResourceType.RawOre, kilograms < 0 ? 0 : kilograms);

        /// <summary>"Fatigue 35%".</summary>
        public static string FatigueText(int fatigue) => "Fatigue " + fatigue + "%";

        /// <summary>"Job: Mining Test Vein A" or "Job: Idle".</summary>
        public static string JobText(string job) => "Job: " + (string.IsNullOrEmpty(job) ? "None" : job);

        /// <summary>What a miner is doing, one word (STEP 063): Idle, Moving, Mining, Driving, Resting, Finishing.</summary>
        public static string ActivityText(MinerActivity activity) => activity.ToString();

        /// <summary>Status line in the details (STEP 063): "Status: Mining".</summary>
        public static string StatusText(MinerActivity activity) => "Status: " + ActivityText(activity);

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

        /// <summary>The question in the confirm window.</summary>
        public static string ConfirmText(string name, string job)
        {
            string text = "Fire " + name + "?\nThe hire cost is not paid back.";
            return string.IsNullOrEmpty(job) ? text : text + "\nThey will stop: " + job + ".";
        }

        /// <summary>The message after confirming.</summary>
        public static string ResultText(DismissResult result, string name)
        {
            switch (result)
            {
                case DismissResult.Success: return name + " has left the mine.";
                case DismissResult.UnknownWorker: return "That worker is no longer hired.";
                default: return "Could not fire " + name + " (" + result + ").";
            }
        }
    }
}
