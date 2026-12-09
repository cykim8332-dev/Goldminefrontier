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

        /// <summary>"XP 1,250".</summary>
        public static string ExperienceText(long experience) => "XP " + experience.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>"Fatigue 35%".</summary>
        public static string FatigueText(int fatigue) => "Fatigue " + fatigue + "%";

        /// <summary>"Job: Mining Test Vein A" or "Job: Idle".</summary>
        public static string JobText(string job) => "Job: " + (string.IsNullOrEmpty(job) ? "Idle" : job);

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
