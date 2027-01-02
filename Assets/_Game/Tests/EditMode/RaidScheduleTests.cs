using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 106 (done criterion: mine management and the defence are joined) — the raid roll (none before day 3, about 20% a day, a
    /// rest day after a raid, one a day), the arrival between 06:00 and 22:00 with the warning an hour before, 2 to 3 thieves from any
    /// side, the development raid, the reinforced vault (+5 minutes a level) and the broken door (5 minutes), the result texts.
    /// (습격 일정·경고·도둑 수·방향, 강화 금 창고·문 피해, 결과 글자)
    /// </summary>
    public class RaidScheduleTests
    {
        private static RaidRules Always => new RaidRules(3, 100, 2, 3, 60, 360, 1320, 1, 5, 5, 200);

        private static RaidSchedule Schedule(RaidRules rules, ulong seed = 7) => new RaidSchedule(rules, new GameRandom(seed));

        [Test]
        public void DefaultNumbers_AreTheDevelopersTestValues()
        {
            RaidRules r = RaidRules.Default;
            Assert.AreEqual(3, r.FirstDay);
            Assert.AreEqual(20, r.DailyChancePercent);
            Assert.AreEqual(2, r.MinThieves);
            Assert.AreEqual(3, r.MaxThieves);
            Assert.AreEqual(60, r.WarningMinutes);
            Assert.AreEqual(1, r.RestDays);
            Assert.AreEqual(5, r.ExtraStealMinutesPerLevel);
            Assert.AreEqual(5, r.BrokenDoorStealMinutes);
            Assert.AreEqual(200, r.RepairCost);
            Assert.AreEqual(7, r.ExtraThiefEveryDays, "STEP 133: one more thief every 7 days");
            Assert.AreEqual(2, r.MaxExtraThieves, "STEP 133: at most 2 more");
            Assert.IsTrue(r.IsValid(new List<string>()));
        }

        [TestCase(1, 2, 3)]
        [TestCase(7, 2, 3)]
        [TestCase(8, 3, 4)]
        [TestCase(14, 3, 4)]
        [TestCase(15, 4, 5)]
        [TestCase(400, 4, 5)]
        public void Raids_GrowByOneThiefEverySevenDays_UpToTwoMore(int day, int fewest, int most)
        {
            RaidRules.Default.ThievesOn(day, out int low, out int high);
            Assert.AreEqual(fewest, low);
            Assert.AreEqual(most, high);
        }

        [Test]
        public void GrowingRaids_PlanOnlyThatDaysThieves_AndBothEndsHappen()
        {
            var rules = new RaidRules(3, 100, 2, 3, 60, 360, 1320, 1, 5, 5, 200, 7, 2);
            var late = new HashSet<int>();
            for (int day = 3; day < 400; day++)
            {
                Assert.IsTrue(Schedule(rules, (ulong)day).TryPlanDay(day, out RaidPlan plan));
                rules.ThievesOn(day, out int low, out int high);
                Assert.That(plan.Thieves, Is.InRange(low, high), "day " + day);
                if (day >= 15)
                {
                    late.Add(plan.Thieves);
                }
            }
            CollectionAssert.AreEquivalent(new[] { 4, 5 }, late, "4 and 5 both happen from day 15");
            var errors = new List<string>();
            Assert.IsFalse(new RaidRules(3, 20, 2, 3, 60, 360, 1320, 1, 5, 5, 200, -1, 0).IsValid(errors), "a negative growth is reported");
            Assert.IsNotEmpty(errors);
        }

        [Test]
        public void NoRaid_BeforeDay3()
        {
            RaidSchedule s = Schedule(Always);
            Assert.IsFalse(s.TryPlanDay(1, out _));
            Assert.IsFalse(s.TryPlanDay(2, out _));
            Assert.IsTrue(s.TryPlanDay(3, out RaidPlan plan));
            Assert.AreEqual(3, plan.Day);
        }

        [Test]
        public void Arrival_Between6And22_WarningAnHourBefore_2To3Thieves_AnySide()
        {
            var sides = new HashSet<RaidSide>();
            var counts = new HashSet<int>();
            for (int day = 3; day < 400; day++)
            {
                RaidSchedule s = Schedule(Always, (ulong)day);
                Assert.IsTrue(s.TryPlanDay(day, out RaidPlan plan));
                long dayStart = GameClock.ToTotalMinutes(day, 0, 0);
                Assert.GreaterOrEqual(plan.ArriveMinute, dayStart + 6 * 60);
                Assert.LessOrEqual(plan.ArriveMinute, dayStart + 22 * 60);
                Assert.AreEqual(plan.ArriveMinute - 60, plan.WarnMinute);
                Assert.That(plan.Thieves, Is.InRange(2, 3));
                sides.Add(plan.Side);
                counts.Add(plan.Thieves);
            }
            Assert.AreEqual(4, sides.Count, "every side happens");
            Assert.AreEqual(2, counts.Count, "2 and 3 both happen");
        }

        [Test]
        public void AboutOneDayInFive()
        {
            var rules = new RaidRules(3, 20, 2, 3, 60, 360, 1320, 0, 5, 5, 200);
            RaidSchedule s = Schedule(rules, 12345);
            int raids = 0;
            for (int day = 3; day < 2003; day++)
            {
                if (s.TryPlanDay(day, out _))
                {
                    raids++;
                }
            }
            Assert.That(raids, Is.InRange(330, 470), "20% of 2000 days is 400");
        }

        [Test]
        public void RestDayAfterARaid_AndOneRaidADay()
        {
            RaidSchedule s = Schedule(Always);
            Assert.IsTrue(s.TryPlanDay(5, out _));
            s.MarkRaid(5);
            Assert.IsFalse(s.TryPlanDay(5, out _), "one raid a day");
            Assert.IsFalse(s.TryPlanDay(6, out _), "the next day is quiet");
            Assert.IsTrue(s.TryPlanDay(7, out _));
            s.ResetToNewGame();
            Assert.AreEqual(0, s.LastRaidDay);
        }

        [Test]
        public void DevelopmentRaid_WarnsNow_ArrivesAnHourLater()
        {
            RaidSchedule s = Schedule(RaidRules.Default);
            long now = GameClock.ToTotalMinutes(1, 9, 30);
            RaidPlan plan = s.PlanNow(now);
            Assert.AreEqual(now, plan.WarnMinute);
            Assert.AreEqual(now + 60, plan.ArriveMinute);
            Assert.AreEqual(1, plan.Day);
            Assert.That(plan.Thieves, Is.InRange(2, 3));
        }

        [Test]
        public void BadNumbers_AreRefused()
        {
            Assert.Throws<System.ArgumentException>(() => Schedule(new RaidRules(0, 20, 2, 3, 60, 360, 1320, 1, 5, 5, 200)));
            Assert.Throws<System.ArgumentException>(() => Schedule(new RaidRules(3, 120, 2, 3, 60, 360, 1320, 1, 5, 5, 200)));
            Assert.Throws<System.ArgumentException>(() => Schedule(new RaidRules(3, 20, 3, 2, 60, 360, 1320, 1, 5, 5, 200)));
            Assert.Throws<System.ArgumentException>(() => Schedule(new RaidRules(3, 20, 2, 3, 60, 30, 1320, 1, 5, 5, 200)));
        }

        [Test]
        public void ReinforcedVault_TakesLonger_BrokenDoorIsQuick()
        {
            var go = new GameObject("vault");
            try
            {
                RaidTarget t = go.AddComponent<RaidTarget>();
                RaidRules r = RaidRules.Default;
                Assert.AreEqual(10, t.StealMinutes(10, r));
                t.SetUpgradeLevel(1);
                Assert.AreEqual(15, t.StealMinutes(10, r));
                t.SetUpgradeLevel(3);
                Assert.AreEqual(25, t.StealMinutes(10, r));
                Assert.IsFalse(t.DoorBroken);
                Assert.AreEqual(VaultRepairResult.NotBroken, t.CanRepair(r));
                t.BreakDoor();
                Assert.AreEqual(5, t.StealMinutes(10, r), "a broken door lets the next thief in quickly");
                t.ResetToNewGame();
                Assert.IsFalse(t.DoorBroken);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Thief_WaitsTheVaultsOwnStealTime()
        {
            var tactics = new ThiefTactics(ThiefBehaviour.Default);
            tactics.SetEdge(-28.5f, -28.5f, 28.5f, 28.5f);
            var id = new GameId(EntityKind.Thief, 1);
            Vector3 vault = new Vector3(12f, 0f, -15f);
            var thieves = new List<ThiefSense>
            {
                new ThiefSense { Id = id, Position = vault, Health = 60, MaxHealth = 60, AttackRange = 1.5f, LastHitBy = GameId.None, LastHitTime = -1d },
            };
            var vaults = new List<VaultSighting> { new VaultSighting(1, vault, true, 20) };
            var orders = new List<ThiefOrder>();
            tactics.Think(0d, 600, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefMode.Stealing, tactics.ModeOf(id));
            tactics.Think(0d, 615, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefOrderKind.Hold, orders[0].Kind, "a reinforced vault (20 min) is not done at 15");
            vaults[0] = new VaultSighting(1, vault, true, 5);
            tactics.Think(0d, 616, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefOrderKind.Steal, orders[0].Kind, "the door broke meanwhile: 5 minutes are over");
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Raid incoming from the east!", RaidFormat.WarningText(RaidSide.East));
            Assert.AreEqual("Raid! Thieves from the north", RaidFormat.BannerText(RaidState.Active, RaidSide.North));
            Assert.AreEqual("", RaidFormat.BannerText(RaidState.Planned, RaidSide.North), "a planned raid is a surprise until the warning");
            var s = new RaidSummary(3, RaidSide.West, 3, 2, 1, 100_000, 50_000, 50_000);
            Assert.AreEqual("Thieves: 3 (2 caught, 1 got away)\nStolen: 100.00 g\nRecovered: 50.00 g\nLost: 50.00 g", RaidFormat.ResultBody(s));
            Assert.AreEqual("Door broken: thieves steal in 5 min", RaidFormat.DoorText(true, 5));
            Assert.AreEqual("Door: thieves need 15 min", RaidFormat.DoorText(false, 15));
            Assert.AreEqual("Repair $200", RaidFormat.RepairText(VaultRepairResult.Success, 200));
            Assert.AreEqual("Not enough money", RaidFormat.RepairText(VaultRepairResult.NotEnoughMoney, 200));
        }
    }
}
