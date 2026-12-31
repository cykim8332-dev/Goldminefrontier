using System.Text;
using GoldMineFrontier.Core;
using GoldMineFrontier.Stats;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the statistics window (STEP 088). English by default (GAME_DESIGN). Columns use TextMeshPro &lt;pos&gt; tags, colours
    /// &lt;color&gt; tags. (통계 창 글자: 오늘·어제 표, 생산 단계 줄, 병목)
    /// </summary>
    public static class StatsFormat
    {
        public const string Title = "Statistics";
        public const string Green = "#7FD67F";
        public const string Red = "#F06A5E";
        public const string Grey = "#A8A8A8";

        private const string TodayColumn = "<pos=46%>";
        private const string YesterdayColumn = "<pos=74%>";
        private const string None = "-";

        private static readonly string[] StageNames = { "Mining", "Hauling", "Crushing", "Gold plant" };

        /// <summary>The Today / Yesterday table. <paramref name="yesterday"/> may be null (first day): its column shows "-".</summary>
        public static string Table(DailyStats today, DailyStats yesterday)
        {
            var b = new StringBuilder();
            b.Append("<color=").Append(Grey).Append('>').Append(TodayColumn).Append(Loc.F("Today (Day {0})", today.day))
                .Append(YesterdayColumn).Append(Loc.T("Yesterday")).Append("</color>");
            Row(b, "Ore mined", Tonnes(today.minedKg), yesterday == null ? None : Tonnes(yesterday.minedKg));
            Row(b, "Ore hauled", Tonnes(today.hauledKg), yesterday == null ? None : Tonnes(yesterday.hauledKg));
            Row(b, "Ore crushed", Tonnes(today.crushedKg), yesterday == null ? None : Tonnes(yesterday.crushedKg));
            Row(b, "Ore processed", Tonnes(today.processedKg), yesterday == null ? None : Tonnes(yesterday.processedKg));
            Row(b, "Gold made", Grams(today.goldMg), yesterday == null ? None : Grams(yesterday.goldMg));
            Row(b, "Revenue", Money.Format(today.revenue), yesterday == null ? None : Money.Format(yesterday.revenue));
            Row(b, "Costs", Money.Format(today.costs), yesterday == null ? None : Money.Format(yesterday.costs));
            Row(b, "Net profit", Profit(today.NetProfit), yesterday == null ? None : Profit(yesterday.NetProfit));
            Row(b, "Investment", Money.Format(today.investment), yesterday == null ? None : Money.Format(yesterday.investment));
            Row(b, "Ore per miner", PerMiner(today), yesterday == null ? None : PerMiner(yesterday));
            Row(b, "Machines running", Running(today), yesterday == null ? None : Running(yesterday));
            return b.ToString();
        }

        /// <summary>"2.50 t (2 miners)", or "-" when nobody dug.</summary>
        public static string PerMiner(DailyStats d) =>
            d.MinerCount == 0 ? None : Loc.F(d.MinerCount == 1 ? "{0} ({1} miner)" : "{0} ({1} miners)", Tonnes(d.KilogramsPerMiner), d.MinerCount);

        /// <summary>"63%", or "-" without machines.</summary>
        public static string Running(DailyStats d) => d.HasEquipment ? d.RunningPercent + "%" : None;

        /// <summary>Profit in green, a loss in red ("-$215").</summary>
        public static string Profit(long dollars) =>
            "<color=" + (dollars < 0 ? Red : Green) + ">" + Money.Format(dollars) + "</color>";

        /// <summary>One line per production stage: the bottleneck stage in red with its reason, the others "OK" in grey.</summary>
        public static string Stages(Bottleneck current)
        {
            var b = new StringBuilder();
            ProductionStage red = BottleneckRules.StageOf(current);
            for (int i = 0; i < StageNames.Length; i++)
            {
                if (i > 0)
                {
                    b.Append('\n');
                }
                bool isRed = current != Bottleneck.None && (int)red == i;
                b.Append("<color=").Append(isRed ? Red : Grey).Append('>').Append(i + 1).Append(". ").Append(Loc.T(StageNames[i]))
                    .Append("<indent=30%>").Append(isRed ? Reason(current) : "OK").Append("</indent></color>");
            }
            return b.ToString();
        }

        /// <summary>The summary under the stages: red "Bottleneck: Crushing (25 of the last 60 min)" or green "No bottleneck in the last hour".</summary>
        public static string Summary(Bottleneck current, int minutes)
        {
            if (current == Bottleneck.None)
            {
                return "<color=" + Green + ">" + Loc.T("No bottleneck in the last hour") + "</color>";
            }
            return "<color=" + Red + ">" + Loc.F("Bottleneck: {0} ({1} of the last {2} min)", Loc.T(StageNames[(int)BottleneckRules.StageOf(current)]),
                minutes, BottleneckTracker.WindowMinutes) + "</color>";
        }

        /// <summary>What is wrong and what helps.</summary>
        public static string Reason(Bottleneck b)
        {
            switch (b)
            {
                case Bottleneck.Mining: return Loc.T("Not enough ore dug: add miners or excavators");
                case Bottleneck.Hauling: return Loc.T("Ore waits in storage: add trucks or drivers");
                case Bottleneck.CrusherFull: return Loc.T("Hopper full: trucks wait to unload");
                case Bottleneck.CrusherOff: return Loc.T("Crusher is off");
                case Bottleneck.PlantSlow: return Loc.T("Crusher output full: gold plant too slow");
                case Bottleneck.PlantOff: return Loc.T("Gold plant is off");
                case Bottleneck.VaultFull: return Loc.T("Gold vault full: sell gold");
                default: return "OK";
            }
        }

        /// <summary>STEP 122-B: the one-line alert for a new bottleneck, "Bottleneck: Hauling — Ore waits in storage: add trucks or drivers".</summary>
        public static string AlertText(Bottleneck b) =>
            b == Bottleneck.None ? "" : Loc.F("Bottleneck: {0} — {1}", Loc.T(StageNames[(int)BottleneckRules.StageOf(b)]), Reason(b));

        private static void Row(StringBuilder b, string label, string today, string yesterday)
        {
            b.Append('\n').Append(Loc.T(label)).Append(TodayColumn).Append(today).Append(YesterdayColumn).Append(yesterday);
        }

        private static string Tonnes(long kg) => ResourceUnits.Format(ResourceType.RawOre, kg);

        private static string Grams(long mg) => ResourceUnits.Format(ResourceType.Gold, mg);
    }
}
