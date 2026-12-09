using System.Globalization;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts and placeholder colors of the hiring screen (STEP 058, English — the font has no Korean yet).
    /// (채용 화면 글자·임시 초상화 색)
    /// </summary>
    public static class HireFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public const string Title = "Hire Workers";
        public const string OpenButton = "Hire";
        public const string EmptyCard = "Hired";
        public const string EmptyCardHint = "New candidates\nwith the next list";

        /// <summary>"Workers 2 / 8".</summary>
        public static string WorkerCountText(int hired, int max) => "Workers " + hired + " / " + max;

        /// <summary>"New list in 5h 07m" (game time until the next list's midnight), "New list soon" when it is due.</summary>
        public static string NextListText(int nextRefreshDay, long totalMinutes)
        {
            long minutes = (nextRefreshDay - 1L) * GameClock.MinutesPerDay - totalMinutes;
            if (minutes <= 0)
            {
                return "New list soon";
            }
            long hours = minutes / GameClock.MinutesPerHour;
            long rest = minutes % GameClock.MinutesPerHour;
            return "New list in " + (hours > 0 ? hours + "h " + rest.ToString("00", Invariant) + "m" : rest + "m");
        }

        /// <summary>"Mining 93%" from an efficiency in permille (rounded down).</summary>
        public static string MiningText(int efficiencyPermille) => "Mining " + (efficiencyPermille / 10) + "%";

        /// <summary>"$85 / day".</summary>
        public static string SalaryText(long dailySalary) => Money.Format(dailySalary) + " / day";

        /// <summary>The hire button text for the current check result.</summary>
        public static string HireButtonText(HireResult check, long hireCost)
        {
            switch (check)
            {
                case HireResult.Success: return "Hire " + Money.Format(hireCost);
                case HireResult.InsufficientFunds: return "Need " + Money.Format(hireCost);
                case HireResult.RosterFull: return "Roster full";
                default: return "Unavailable";
            }
        }

        /// <summary>The message after pressing hire.</summary>
        public static string ResultText(HireResult result, string candidateName)
        {
            switch (result)
            {
                case HireResult.Success: return "Hired " + candidateName + "!";
                case HireResult.InsufficientFunds: return "Not enough money.";
                case HireResult.RosterFull: return "No room: you already have the most workers.";
                case HireResult.CandidateNotAvailable: return "That candidate is no longer available.";
                default: return "Could not hire (" + result + ").";
            }
        }

        /// <summary>"GB" for "Gus Brooks" (first letters of the first two words).</summary>
        public static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "?";
            }
            string[] parts = name.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string initials = parts[0].Substring(0, 1);
            if (parts.Length > 1)
            {
                initials += parts[parts.Length - 1].Substring(0, 1);
            }
            return initials.ToUpperInvariant();
        }

        /// <summary>Stat bar fill, 0..1 for stats 0..100.</summary>
        public static float StatFill(int stat) => Mathf.Clamp01(stat / (float)WorkerStats.Max);

        /// <summary>Placeholder portrait color by worker type (real portraits come with the art steps).</summary>
        public static Color TypeColor(string typeKey)
        {
            switch (typeKey)
            {
                case "worker.rookie": return new Color(0.45f, 0.65f, 0.85f, 1f);
                case "worker.strong": return new Color(0.85f, 0.40f, 0.30f, 1f);
                case "worker.enduring": return new Color(0.40f, 0.75f, 0.45f, 1f);
                case "worker.veteran": return new Color(0.90f, 0.70f, 0.20f, 1f);
                case "worker.technician": return new Color(0.65f, 0.50f, 0.85f, 1f);
                default: return new Color(0.55f, 0.55f, 0.55f, 1f);
            }
        }
    }
}
