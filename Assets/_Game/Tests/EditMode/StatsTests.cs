using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Stats;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 088 business statistics: counting stock and money by reason, profit without investment, machines and miners, midnight
    /// roll-over, the bottleneck rules and the 60-minute window, saving, and the window texts.
    /// (경영 통계: 이유별 집계, 순이익, 장비·광부, 자정, 병목 규칙·60분, 저장, 글자)
    /// </summary>
    public class StatsTests
    {
        private static readonly GameId OreStore = new GameId(EntityKind.Storage, 1);
        private static readonly GameId Hopper = new GameId(EntityKind.Storage, 2);
        private static readonly GameId Vault = new GameId(EntityKind.Storage, 3);
        private static readonly GameId Truck = new GameId(EntityKind.Storage, 4);
        private static long _tx;

        private static GameId Tx() => new GameId(EntityKind.Transaction, ++_tx);

        private static InventoryChangedEvent Stock(GameId storage, string key, long from, long to, string reason) =>
            new InventoryChangedEvent(storage, key, from, to, Tx(), reason);

        private static MoneyChangedEvent Cash(long delta, string reason) => new MoneyChangedEvent(10_000, 10_000 + delta, Tx(), reason);

        [Test]
        public void Classify_SalesRevenue_PurchasesInvestment_RestCosts()
        {
            Assert.AreEqual(StatsMoneyKind.Revenue, StatsBook.Classify("sale.gold"));
            Assert.AreEqual(StatsMoneyKind.Investment, StatsBook.Classify("buy.equipment"));
            Assert.AreEqual(StatsMoneyKind.Investment, StatsBook.Classify("buy.equipment.refund"));
            Assert.AreEqual(StatsMoneyKind.Investment, StatsBook.Classify("hire.worker"));
            Assert.AreEqual(StatsMoneyKind.Investment, StatsBook.Classify("hire.refund"));
            foreach (string cost in new[] { "wage.daily", "wage.backpay", "cost.owed", "cost.equipment", "cost.building", "cost.power",
                         "buy.fuel", "buy.fuel.refund", "repair.equipment", "repair.equipment.refund" })
            {
                Assert.AreEqual(StatsMoneyKind.Cost, StatsBook.Classify(cost), cost);
            }
            Assert.AreEqual(StatsMoneyKind.Ignore, StatsBook.Classify(""));
            Assert.AreEqual(StatsMoneyKind.Ignore, StatsBook.Classify(null));
            Assert.AreEqual(StatsMoneyKind.Ignore, StatsBook.Classify("dev.anything"));
        }

        [Test]
        public void Stock_IsCountedByReason()
        {
            var book = new StatsBook(1);
            book.Record(Stock(OreStore, "ore", 0, 2_500, MiningProduction.Reason));            // mined 2.5 t
            book.Record(Stock(OreStore, "ore", 2_500, 0, "Truck loading"));                     // not counted
            book.Record(Stock(Truck, "ore", 0, 2_500, "Truck loading"));                        // not counted
            book.Record(Stock(Truck, "ore", 2_500, 500, TruckUnloading.Reason));                // the truck side: not counted
            book.Record(Stock(Hopper, "ore", 0, 2_000, TruckUnloading.Reason));                 // hauled 2 t
            book.Record(Stock(Hopper, "ore", 2_000, 1_000, CrusherWork.Reason));                // hopper side: not counted
            book.Record(Stock(Hopper, "crushed_ore", 0, 1_000, CrusherWork.Reason));            // crushed 1 t
            book.Record(Stock(Hopper, "crushed_ore", 1_000, 400, GoldPlantWork.Reason));        // processed 600 kg
            book.Record(Stock(Vault, "gold", 0, 4_590, GoldPlantWork.Reason));                  // gold 4,590 mg
            book.Record(Stock(Vault, "gold", 4_590, 9_000, "dev.fill_vault"));                  // not counted
            book.Record(Stock(Vault, "gold", 9_000, 0, GoldSale.Reason));                       // a sale is money, not production
            book.Record(Stock(OreStore, "ore", 0, 999, ""));                                    // no reason: not counted

            DailyStats t = book.Today;
            Assert.AreEqual(2_500, t.minedKg);
            Assert.AreEqual(2_000, t.hauledKg);
            Assert.AreEqual(1_000, t.crushedKg);
            Assert.AreEqual(600, t.processedKg);
            Assert.AreEqual(4_590, t.goldMg);
        }

        [Test]
        public void Money_ProfitIsRevenueLessCosts_InvestmentApart()
        {
            var book = new StatsBook(1);
            book.Record(Cash(6_000, "sale.gold"));
            book.Record(Cash(-182, "wage.daily"));
            book.Record(Cash(-215, "cost.power"));
            book.Record(Cash(-50, "buy.fuel"));
            book.Record(Cash(50, "buy.fuel.refund"));
            book.Record(Cash(-8_000, "buy.equipment"));
            book.Record(Cash(-300, "hire.worker"));
            book.Record(Cash(500, "dev.money"));

            DailyStats t = book.Today;
            Assert.AreEqual(6_000, t.revenue);
            Assert.AreEqual(397, t.costs, "182 + 215, the fuel was refunded");
            Assert.AreEqual(8_300, t.investment);
            Assert.AreEqual(5_603, t.NetProfit, "6,000 − 397; investment is not in the profit");
        }

        [Test]
        public void Machines_AndMiners_GiveRunningRate_AndOrePerMiner()
        {
            var book = new StatsBook(1);
            Assert.IsFalse(book.Today.HasEquipment);
            Assert.AreEqual(0, book.Today.RunningPercent);
            for (int m = 0; m < 60; m++)
            {
                book.RecordMachines(2, m < 40 ? 1 : 2); // 40 + 40 = 80 of 120 machine minutes
            }
            book.RecordMachines(0, 0);
            book.RecordMachines(1, 5); // more running than owned counts as all of them
            Assert.AreEqual(121, book.Today.equipmentMinutes);
            Assert.AreEqual(81, book.Today.runningMinutes);
            Assert.AreEqual(66, book.Today.RunningPercent, "81/121 = 66.9% rounded down");

            Assert.AreEqual(0, book.Today.KilogramsPerMiner);
            var a = new GameId(EntityKind.Worker, 1);
            var b = new GameId(EntityKind.Worker, 2);
            book.RecordMiner(a);
            book.RecordMiner(a);
            book.RecordMiner(b);
            book.RecordMiner(GameId.None);
            book.Record(Stock(OreStore, "ore", 0, 5_001, MiningProduction.Reason));
            Assert.AreEqual(2, book.Today.MinerCount);
            Assert.AreEqual(2_500, book.Today.KilogramsPerMiner, "5,001 kg / 2, rounded down");
        }

        [Test]
        public void StartDay_TodayBecomesYesterday_Once_AndSkippedDaysAreEmpty()
        {
            var book = new StatsBook(3);
            Assert.IsNull(book.Yesterday);
            book.Record(Cash(600, "sale.gold"));
            book.RecordMiner(new GameId(EntityKind.Worker, 7));

            Assert.IsTrue(book.StartDay(4));
            Assert.AreEqual(3, book.Yesterday.day);
            Assert.AreEqual(600, book.Yesterday.revenue);
            Assert.AreEqual(4, book.Today.day);
            Assert.AreEqual(0, book.Today.revenue);
            Assert.AreEqual(0, book.Today.MinerCount);
            book.RecordMiner(new GameId(EntityKind.Worker, 7));
            Assert.AreEqual(1, book.Today.MinerCount, "a new day counts the miner again");

            Assert.IsFalse(book.StartDay(4), "the same midnight twice");
            Assert.IsFalse(book.StartDay(2), "time does not go back");
            Assert.AreEqual(3, book.Yesterday.day);

            Assert.IsTrue(book.StartDay(9));
            Assert.AreEqual(8, book.Yesterday.day, "after skipped days yesterday is the empty day before");
            Assert.AreEqual(0, book.Yesterday.MinerCount);
        }

        [Test]
        public void Rules_FindTheStageThatHoldsProductionUp()
        {
            Bottleneck Judge(CrusherState c, GoldPlantState p, long ore, long hopper) =>
                BottleneckRules.Judge(new ProductionSnapshot(c, p, ore, hopper, 20_000));

            Assert.AreEqual(Bottleneck.VaultFull, Judge(CrusherState.Crushing, GoldPlantState.VaultFull, 0, 0));
            Assert.AreEqual(Bottleneck.PlantSlow, Judge(CrusherState.OutputFull, GoldPlantState.Processing, 0, 5_000));
            Assert.AreEqual(Bottleneck.PlantOff, Judge(CrusherState.OutputFull, GoldPlantState.Off, 0, 5_000));
            Assert.AreEqual(Bottleneck.CrusherOff, Judge(CrusherState.Off, GoldPlantState.NoOre, 30_000, 0));
            Assert.AreEqual(Bottleneck.CrusherFull, Judge(CrusherState.Crushing, GoldPlantState.Processing, 0, 20_000));
            Assert.AreEqual(Bottleneck.Hauling, Judge(CrusherState.NoOre, GoldPlantState.Processing, BottleneckRules.HaulableKilograms, 0));
            Assert.AreEqual(Bottleneck.Mining, Judge(CrusherState.NoOre, GoldPlantState.NoOre, BottleneckRules.HaulableKilograms - 1, 0));
            Assert.AreEqual(Bottleneck.PlantOff, Judge(CrusherState.Crushing, GoldPlantState.Off, 0, 3_000));
            Assert.AreEqual(Bottleneck.None, Judge(CrusherState.Crushing, GoldPlantState.Processing, 50_000, 3_000));
            Assert.AreEqual(Bottleneck.None, Judge(CrusherState.Crushing, GoldPlantState.NoOre, 0, 1_000), "the plant waits for the crusher's first ton");

            Assert.AreEqual(ProductionStage.Mining, BottleneckRules.StageOf(Bottleneck.Mining));
            Assert.AreEqual(ProductionStage.Hauling, BottleneckRules.StageOf(Bottleneck.Hauling));
            Assert.AreEqual(ProductionStage.Crushing, BottleneckRules.StageOf(Bottleneck.CrusherFull));
            Assert.AreEqual(ProductionStage.Crushing, BottleneckRules.StageOf(Bottleneck.CrusherOff));
            Assert.AreEqual(ProductionStage.Gold, BottleneckRules.StageOf(Bottleneck.PlantSlow));
            Assert.AreEqual(ProductionStage.Gold, BottleneckRules.StageOf(Bottleneck.PlantOff));
            Assert.AreEqual(ProductionStage.Gold, BottleneckRules.StageOf(Bottleneck.VaultFull));
        }

        [Test]
        public void Tracker_PicksTheLongestHoldUp_OfTheLastHour()
        {
            var tracker = new BottleneckTracker();
            Assert.AreEqual(Bottleneck.None, tracker.Current(out int minutes));
            for (int i = 0; i < BottleneckTracker.MinMinutes - 1; i++)
            {
                tracker.Add(Bottleneck.Hauling);
            }
            Assert.AreEqual(Bottleneck.None, tracker.Current(out minutes), "9 minutes is a short wait");
            tracker.Add(Bottleneck.Hauling);
            Assert.AreEqual(Bottleneck.Hauling, tracker.Current(out minutes));
            Assert.AreEqual(10, minutes);

            for (int i = 0; i < 12; i++)
            {
                tracker.Add(Bottleneck.CrusherFull);
            }
            for (int i = 0; i < 20; i++)
            {
                tracker.Add(Bottleneck.None);
            }
            Assert.AreEqual(Bottleneck.CrusherFull, tracker.Current(out minutes), "the longest one, even with calm minutes in between");
            Assert.AreEqual(12, minutes);
            Assert.AreEqual(Bottleneck.None, tracker.Latest);

            for (int i = 0; i < BottleneckTracker.WindowMinutes; i++)
            {
                tracker.Add(Bottleneck.None);
            }
            Assert.AreEqual(BottleneckTracker.WindowMinutes, tracker.Count);
            Assert.AreEqual(Bottleneck.None, tracker.Current(out minutes), "older than an hour is forgotten");
            Assert.AreEqual(0, tracker.MinutesOf(Bottleneck.CrusherFull));

            tracker.Clear();
            for (int i = 0; i < 15; i++)
            {
                tracker.Add(Bottleneck.VaultFull);
                tracker.Add(Bottleneck.Mining);
            }
            Assert.AreEqual(Bottleneck.Mining, tracker.Current(out minutes), "a tie goes to the earlier stage");
        }

        [Test]
        public void Save_RoundTrips_AndBadDataIsRefused()
        {
            var book = new StatsBook(5);
            book.Record(Cash(6_000, "sale.gold"));
            book.RecordMiner(new GameId(EntityKind.Worker, 3));
            book.StartDay(6);
            book.Record(Stock(OreStore, "ore", 0, 1_200, MiningProduction.Reason));
            book.RecordMachines(2, 1);
            book.RecordMiner(new GameId(EntityKind.Worker, 4));
            string json = book.CaptureJson();

            var copy = new StatsBook(1);
            Assert.IsTrue(copy.TryValidateJson(json, 1, out string error), error);
            copy.RestoreJson(json, 1);
            Assert.AreEqual(6, copy.Today.day);
            Assert.AreEqual(1_200, copy.Today.minedKg);
            Assert.AreEqual(1, copy.Today.runningMinutes);
            Assert.AreEqual(5, copy.Yesterday.day);
            Assert.AreEqual(6_000, copy.Yesterday.revenue);
            copy.RecordMiner(new GameId(EntityKind.Worker, 4));
            Assert.AreEqual(1, copy.Today.MinerCount, "restored miners are not counted twice");

            var first = new StatsBook(1);
            var restored = new StatsBook(9);
            restored.RestoreJson(first.CaptureJson(), 1);
            Assert.IsNull(restored.Yesterday, "no yesterday on the first day");

            Assert.IsFalse(copy.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(copy.TryValidateJson("", 1, out _));
            Assert.IsFalse(copy.TryValidateJson("{\"today\":{\"day\":0}}", 1, out _), "day 0");
            Assert.IsFalse(copy.TryValidateJson("{\"today\":{\"day\":2,\"minedKg\":-1}}", 1, out _), "negative ore");
            Assert.IsFalse(copy.TryValidateJson("{\"today\":{\"day\":2,\"equipmentMinutes\":1,\"runningMinutes\":2}}", 1, out _));
            Assert.IsFalse(copy.TryValidateJson("{\"today\":{\"day\":2,\"miners\":[3,3]}}", 1, out _), "repeated miner");
            Assert.IsFalse(copy.TryValidateJson("{\"today\":{\"day\":4},\"hasYesterday\":true,\"yesterday\":{\"day\":2}}", 1, out _),
                "yesterday must be the day before");

            copy.ResetToNewGame(3);
            Assert.AreEqual(3, copy.Today.day);
            Assert.IsNull(copy.Yesterday);
            Assert.AreEqual(0, copy.Today.minedKg);
        }

        [Test]
        public void Texts_ShowTodayYesterday_StagesAndBottleneck()
        {
            var book = new StatsBook(1);
            book.Record(Stock(OreStore, "ore", 0, 12_400, MiningProduction.Reason));
            book.Record(Stock(Vault, "gold", 0, 76_500, GoldPlantWork.Reason));
            book.Record(Cash(-400, "wage.daily"));
            string first = StatsFormat.Table(book.Today, null);
            StringAssert.Contains("Today (Day 1)", first);
            StringAssert.Contains("Ore mined<pos=46%>12.40 t<pos=74%>-", first);
            StringAssert.Contains("Gold made<pos=46%>76.50 g", first);
            StringAssert.Contains("<color=" + StatsFormat.Red + ">-$400</color>", first, "a loss in red");
            StringAssert.Contains("Machines running<pos=46%>-", first, "no machines");

            book.RecordMiner(new GameId(EntityKind.Worker, 1));
            book.RecordMiner(new GameId(EntityKind.Worker, 2));
            book.RecordMachines(4, 1);
            Assert.AreEqual("6.20 t (2 miners)", StatsFormat.PerMiner(book.Today));
            Assert.AreEqual("25%", StatsFormat.Running(book.Today));
            book.StartDay(2);
            book.Record(Cash(6_000, "sale.gold"));
            string second = StatsFormat.Table(book.Today, book.Yesterday);
            StringAssert.Contains("Ore mined<pos=46%>0.00 t<pos=74%>12.40 t", second);
            StringAssert.Contains("Revenue<pos=46%>$6,000<pos=74%>$0", second);
            StringAssert.Contains("<color=" + StatsFormat.Green + ">$6,000</color>", second, "profit in green");

            string calm = StatsFormat.Stages(Bottleneck.None);
            Assert.AreEqual(4, calm.Split('\n').Length);
            StringAssert.DoesNotContain(StatsFormat.Red, calm);
            string held = StatsFormat.Stages(Bottleneck.Hauling);
            StringAssert.Contains("<color=" + StatsFormat.Red + ">2. Hauling<indent=30%>Ore waits in storage: add trucks or drivers</indent></color>", held);
            StringAssert.Contains("<color=" + StatsFormat.Grey + ">3. Crushing<indent=30%>OK</indent></color>", held);
            Assert.AreEqual("<color=" + StatsFormat.Red + ">Bottleneck: Hauling (25 of the last 60 min)</color>",
                StatsFormat.Summary(Bottleneck.Hauling, 25));
            StringAssert.Contains("No bottleneck", StatsFormat.Summary(Bottleneck.None, 0));
            StringAssert.Contains("Gold plant", StatsFormat.Summary(Bottleneck.VaultFull, 30));
            Assert.AreEqual("Gold vault full: sell gold", StatsFormat.Reason(Bottleneck.VaultFull));
        }
    }
}
