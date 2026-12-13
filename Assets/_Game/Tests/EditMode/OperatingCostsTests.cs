using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Processing;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 087 (done criterion: real operating costs reach the central economy exactly) — at midnight the ledger pays old owed costs
    /// first, then equipment upkeep, building operating costs and power, each as far as the money goes, keeps the rest as owed and
    /// never bills a day twice. Power is counted by the tonnes processed ($2/t crushing, $3/t gold plant) with parts of a dollar
    /// carried. Also skipped days, saving, random days (billed = paid + owed) and the notice text.
    /// (운영비: 밀린 비용 → 장비 → 시설 → 전력, 모자라면 밀린 비용, 하루 한 번, 전력비 나머지, 저장, 무작위, 알림 글자)
    /// </summary>
    public class OperatingCostsTests
    {
        private sealed class FixedSource : IOperatingCostSource
        {
            public FixedSource(OperatingCostKind kind, long perDay)
            {
                Kind = kind;
                PerDay = perDay;
            }

            public OperatingCostKind Kind { get; }
            public long PerDay { get; set; }
            public long TakeDueCost(int days) => PerDay * days;
        }

        private EventBus _events;
        private Wallet _wallet;
        private OperatingCosts _costs;
        private FixedSource _equipment;
        private FixedSource _buildings;
        private PowerMeter _power;
        private long _nextTx;
        private readonly List<OperatingCostsPaidEvent> _bills = new List<OperatingCostsPaidEvent>();
        private readonly List<string> _reasons = new List<string>();

        private void Build(long money)
        {
            _nextTx = 0;
            _bills.Clear();
            _reasons.Clear();
            _events = new EventBus();
            _events.Subscribe<OperatingCostsPaidEvent>(e => _bills.Add(e));
            _events.Subscribe<MoneyChangedEvent>(e => _reasons.Add(e.Reason));
            _wallet = new Wallet(_events, money, 999_999_999_999);
            _costs = new OperatingCosts(_events, _wallet, Tx, 1);
            _equipment = new FixedSource(OperatingCostKind.Equipment, 70); // excavator $40 + truck $30
            _buildings = new FixedSource(OperatingCostKind.Building, 45);  // crusher 20 + vault 10 + ore 10 + fuel 5
            _power = new PowerMeter(2, 3);
            Assert.IsTrue(_costs.AddSource(_equipment));
            Assert.IsTrue(_costs.AddSource(_buildings));
            Assert.IsTrue(_costs.AddSource(_power));
            Assert.IsFalse(_costs.AddSource(_power), "added once");
        }

        [SetUp]
        public void SetUp() => Build(10_000);

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        [Test]
        public void Midnight_BillsEquipmentBuildingsAndPower_Once()
        {
            Assert.AreEqual(0, _costs.PaidThroughDay, "a new game on day 1 has billed nothing yet");
            _power.AddCrushed(10_000);   // 10 t x $2 = $20
            _power.AddProcessed(10_000); // 10 t x $3 = $30
            Assert.IsTrue(_costs.OnDayStarted(2));
            Assert.AreEqual(10_000 - 70 - 45 - 50, _wallet.Balance);
            Assert.AreEqual(1, _bills.Count);
            OperatingCostsPaidEvent bill = _bills[0];
            Assert.AreEqual(1, bill.Day);
            Assert.AreEqual(70, bill.Equipment);
            Assert.AreEqual(45, bill.Building);
            Assert.AreEqual(50, bill.Power);
            Assert.AreEqual(165, bill.Total);
            Assert.AreEqual(165, bill.Paid);
            Assert.AreEqual(0, bill.Owed);
            CollectionAssert.AreEqual(new[] { "cost.equipment", "cost.building", "cost.power" }, _reasons, "one transaction each, in order");

            Assert.IsFalse(_costs.OnDayStarted(2), "the same midnight again");
            Assert.IsFalse(_costs.BillDay(0), "an old day");
            Assert.AreEqual(10_000 - 165, _wallet.Balance, "never billed twice");
            Assert.AreEqual(1, _bills.Count);
        }

        [Test]
        public void Power_IsByTheTonne_AndPartsOfADollarCarryOver()
        {
            _power.AddCrushed(1_499); // $2.998
            Assert.AreEqual(2_998, _power.MilliDollars);
            Assert.AreEqual(2, _power.TakeDueCost(1));
            Assert.AreEqual(998, _power.MilliDollars, "the part of a dollar is kept");
            _power.AddProcessed(1); // + $0.003
            Assert.AreEqual(1, _power.TakeDueCost(1));
            Assert.AreEqual(1, _power.MilliDollars);
            _power.AddCrushed(-50);
            Assert.AreEqual(1, _power.MilliDollars, "negative work is ignored");
            Assert.Throws<ArgumentOutOfRangeException>(() => new PowerMeter(-1, 3));
        }

        [Test]
        public void NotEnoughMoney_PaysWhatItCan_InOrder_AndKeepsTheRestOwed_ThenPaysItFirst()
        {
            Build(80);
            Assert.IsTrue(_costs.OnDayStarted(2));
            Assert.AreEqual(0, _wallet.Balance, "everything the wallet had");
            Assert.AreEqual(35, _costs.Owed, "equipment $70 paid, buildings $10 of $45");
            Assert.AreEqual(80, _bills[0].Paid);
            Assert.AreEqual(35, _bills[0].Owed);
            CollectionAssert.AreEqual(new[] { "cost.equipment", "cost.building" }, _reasons);

            Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(Tx(), 1_000, "sale.gold"));
            _reasons.Clear();
            Assert.IsTrue(_costs.OnDayStarted(3));
            Assert.AreEqual(1_000 - 35 - 115, _wallet.Balance);
            Assert.AreEqual(0, _costs.Owed);
            Assert.AreEqual(150, _bills[1].Paid, "owed $35 + today $115");
            CollectionAssert.AreEqual(new[] { "cost.owed", "cost.equipment", "cost.building" }, _reasons, "owed first");
        }

        [Test]
        public void NoMoney_EverythingIsOwed_AndNothingGoesNegative()
        {
            Build(0);
            _power.AddCrushed(5_000);
            Assert.IsTrue(_costs.OnDayStarted(2));
            Assert.AreEqual(0, _wallet.Balance);
            Assert.AreEqual(125, _costs.Owed);
            Assert.IsTrue(_costs.OnDayStarted(3));
            Assert.AreEqual(125 + 115, _costs.Owed, "owed grows; machines keep working");
            Assert.AreEqual(0, _wallet.Balance);
        }

        [Test]
        public void SkippedDays_AreAllBilled_FixedCostsPerDay_PowerAsUsed()
        {
            _power.AddCrushed(1_000);
            Assert.IsTrue(_costs.OnDayStarted(5)); // days 1-4
            Assert.AreEqual(4, _bills[0].Day);
            Assert.AreEqual(280, _bills[0].Equipment);
            Assert.AreEqual(180, _bills[0].Building);
            Assert.AreEqual(2, _bills[0].Power);
            Assert.AreEqual(4, _costs.PaidThroughDay);
        }

        [Test]
        public void NothingDue_PublishesNothing()
        {
            _equipment.PerDay = 0;
            _buildings.PerDay = 0;
            Assert.IsTrue(_costs.OnDayStarted(2));
            Assert.AreEqual(0, _bills.Count);
            Assert.AreEqual(10_000, _wallet.Balance);
        }

        [Test]
        public void BuildingCards_AreAddedUp()
        {
            var vault = ScriptableObject.CreateInstance<BuildingDefinition>(); // default $10 a day
            var ore = ScriptableObject.CreateInstance<BuildingDefinition>();
            try
            {
                var source = new BuildingCostSource(() => new[] { vault, ore, null });
                Assert.AreEqual(OperatingCostKind.Building, source.Kind);
                Assert.AreEqual(20, source.CostPerDay);
                Assert.AreEqual(60, source.TakeDueCost(3));
                Assert.AreEqual(0, source.TakeDueCost(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(vault);
                UnityEngine.Object.DestroyImmediate(ore);
            }
        }

        [Test]
        public void Save_KeepsTheDayOwedAndPowerMeter()
        {
            Build(50);
            _power.AddCrushed(1_499);
            _costs.OnDayStarted(2);
            string json = _costs.CaptureJson();
            string power = _power.CaptureJson();
            Assert.IsTrue(_costs.TryValidateJson(json, 1, out _));

            var restored = new OperatingCosts(_events, _wallet, Tx, 1);
            restored.RestoreJson(json, 1);
            Assert.AreEqual(1, restored.PaidThroughDay);
            Assert.AreEqual(_costs.Owed, restored.Owed);
            Assert.IsFalse(restored.OnDayStarted(2), "a loaded game does not bill the same day again");
            var meter = new PowerMeter(2, 3);
            meter.RestoreJson(power, 1);
            Assert.AreEqual(998, meter.MilliDollars);

            Assert.IsFalse(restored.TryValidateJson(json, 2, out _));
            Assert.IsFalse(restored.TryValidateJson("", 1, out _));
            Assert.IsFalse(restored.TryValidateJson("{\"paidThroughDay\":1,\"owed\":-5}", 1, out _));
            Assert.IsFalse(meter.TryValidateJson("{\"milliDollars\":-1}", 1, out _));
            restored.ResetToNewGame(7);
            Assert.AreEqual(6, restored.PaidThroughDay);
            Assert.AreEqual(0, restored.Owed);
        }

        [Test]
        public void RandomDays_BilledEqualsPaidPlusOwed_AndMoneyNeverGoesNegative()
        {
            Build(500);
            var random = new System.Random(87);
            long billed = 0, paid = 0, income = 0;
            int day = 1;
            for (int i = 0; i < 3000; i++)
            {
                _equipment.PerDay = random.Next(0, 200);
                _buildings.PerDay = random.Next(0, 100);
                _power.AddCrushed(random.Next(0, 30_000));
                _power.AddProcessed(random.Next(0, 30_000));
                if (random.Next(3) == 0)
                {
                    long add = random.Next(1, 800);
                    Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(Tx(), add, "sale.gold"));
                    income += add;
                }
                day += random.Next(4) == 0 ? 2 : 1;
                int before = _bills.Count;
                _costs.OnDayStarted(day);
                if (_bills.Count > before)
                {
                    billed += _bills[_bills.Count - 1].Total;
                    paid += _bills[_bills.Count - 1].Paid;
                }
                Assert.GreaterOrEqual(_wallet.Balance, 0);
                Assert.AreEqual(billed, paid + _costs.Owed, "billed = paid + owed on day " + day);
                Assert.AreEqual(500 + income - paid, _wallet.Balance, "only the costs left the wallet on day " + day);
            }
        }

        [Test]
        public void NoticeText()
        {
            Assert.AreEqual("Daily costs: -$135 (equipment $70, buildings $45, power $20)",
                OperatingCostsFormat.Notice(new OperatingCostsPaidEvent(1, 70, 45, 20, 135, 0)));
            Assert.AreEqual("Daily costs: -$135 (equipment $70, buildings $45, power $20) · Owed $40",
                OperatingCostsFormat.Notice(new OperatingCostsPaidEvent(1, 70, 45, 20, 95, 40)));
            Assert.IsNull(OperatingCostsFormat.Notice(new OperatingCostsPaidEvent(1, 0, 0, 0, 0, 0)));
        }
    }
}
