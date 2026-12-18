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

        /// <summary>Placeholder portrait color by worker type — the same color as the miner in the mine (STEP 062, <see cref="WorkerTypeColors"/>).</summary>
        public static Color TypeColor(string typeKey) => WorkerTypeColors.For(typeKey);

        /// <summary>The type color made lighter, so its name can be read on the dark windows (STEP 114).</summary>
        public static Color TypeTextColor(string typeKey) => Color.Lerp(WorkerTypeColors.For(typeKey), Color.white, 0.4f);
    }
}
