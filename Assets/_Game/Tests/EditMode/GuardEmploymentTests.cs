using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 100: hiring, firing and paying guards (developer decisions) — $500 once per guard ("hire.guard"), at most 4, firing is
    /// free, $120 a day at midnight with the same rules as the miners (owed wages, Unpaid, owed first, once a day, dropped when
    /// fired). Each guard is a combat character (Guard#n) of the guard card.
    /// (경비원 고용·해고·급여 계산)
    /// </summary>
    public class GuardEmploymentTests
    {
        private EventBus _bus;
        private IdGenerator _ids;
        private Wallet _wallet;
        private CombatRoster _combat;
        private GuardHiring _hiring;
        private GuardPayroll _payroll;
        private int _day;
        private int _names;
        private readonly List<GuardHiredEvent> _hired = new List<GuardHiredEvent>();
        private readonly List<GuardFiredEvent> _fired = new List<GuardFiredEvent>();
        private readonly List<string> _reasons = new List<string>();

        private static readonly GuardRules Rules = new GuardRules(500, 120, 4, 15f);

        [SetUp]
        public void SetUp()
        {
            Setup(10_000);
        }

        private void Setup(long money)
        {
            _bus = new EventBus();
            _ids = new IdGenerator();
            _wallet = new Wallet(_bus, money, Money.MaxAmount);
            _bus.Subscribe<GuardHiredEvent>(e => _hired.Add(e));
            _bus.Subscribe<GuardFiredEvent>(e => _fired.Add(e));
            _bus.Subscribe<MoneyChangedEvent>(e => _reasons.Add(e.Reason));
            _combat = new CombatRoster(_ids.Next);
            var card = AssetDatabase.LoadAssetAtPath<CombatantDefinition>("Assets/_Game/Data/Configs/Combat/Combatant_Guard.asset");
            _day = 1;
            _names = 0;
            _hiring = new GuardHiring(_combat, card, Rules, _wallet, () => _ids.Next(EntityKind.Transaction), () => "Guard Name " + (++_names), _bus);
            _payroll = new GuardPayroll(_hiring, _wallet, () => _ids.Next(EntityKind.Transaction), () => _day);
        }

        [TearDown]
        public void TearDown()
        {
            _hired.Clear();
            _fired.Clear();
            _reasons.Clear();
        }

        private GuardRecord Hire()
        {
            Assert.AreEqual(GuardResult.Success, _hiring.TryHire(out GuardRecord guard));
            return guard;
        }

        private void SetMoney(long target)
        {
            if (_wallet.Balance > target)
            {
                Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(_ids.Next(EntityKind.Transaction), _wallet.Balance - target, "test.set"));
            }
            else if (_wallet.Balance < target)
            {
                Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(_ids.Next(EntityKind.Transaction), target - _wallet.Balance, "test.set"));
            }
            _reasons.Clear();
        }

        [Test]
        public void Hire_PaysOnce_MakesAGuardCombatCharacter_AndOneEvent()
        {
            GuardRecord guard = Hire();
            Assert.AreEqual(9_500, _wallet.Balance, "$500 once");
            CollectionAssert.AreEqual(new[] { GuardHiring.PaymentReason }, _reasons);
            Assert.AreEqual(EntityKind.Guard, guard.Id.Kind);
            Assert.AreEqual("Guard Name 1", guard.Name);
            Assert.AreEqual(120, guard.DailyWage);
            Assert.AreEqual(0, guard.Place);
            Assert.IsTrue(_combat.TryGet(guard.Id, out CombatUnit unit), "the same id in the combat roster");
            Assert.AreEqual(CombatFaction.Ally, unit.Faction);
            Assert.AreEqual(100, unit.Health);
            Assert.AreEqual(1, _hired.Count);
            Assert.AreEqual(guard.Id, _hired[0].GuardId);
            Assert.AreEqual(500, _hired[0].Cost);
            Assert.AreEqual(1, _hiring.Count);
        }

        [Test]
        public void AtMostFourGuards_TheFifthIsRefused_NothingChanges()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(i, Hire().Place, "the first free place");
            }
            Assert.AreEqual(8_000, _wallet.Balance);
            Assert.AreEqual(GuardResult.Full, _hiring.CheckHire());
            Assert.AreEqual(GuardResult.Full, _hiring.TryHire(out GuardRecord none));
            Assert.IsNull(none);
            Assert.AreEqual(8_000, _wallet.Balance);
            Assert.AreEqual(4, _combat.Count);
            Assert.AreEqual(4, _hired.Count);
        }

        [Test]
        public void NotEnoughMoney_IsRefused_NothingChanges()
        {
            SetMoney(499);
            Assert.AreEqual(GuardResult.NotEnoughMoney, _hiring.CheckHire());
            Assert.AreEqual(GuardResult.NotEnoughMoney, _hiring.TryHire(out _));
            Assert.AreEqual(499, _wallet.Balance);
            Assert.AreEqual(0, _hiring.Count);
            Assert.AreEqual(0, _combat.Count);
            Assert.IsEmpty(_hired);
            SetMoney(500);
            Hire();
            Assert.AreEqual(0, _wallet.Balance, "exactly enough is fine");
        }

        [Test]
        public void HiringFromInsideAHireEvent_IsRefused_PaidOnce()
        {
            GuardResult inner = GuardResult.Success;
            _bus.Subscribe<GuardHiredEvent>(e => inner = _hiring.TryHire(out _));
            Hire();
            Assert.AreEqual(GuardResult.Busy, inner, "a second hire while the first is running");
            Assert.AreEqual(1, _hiring.Count);
            Assert.AreEqual(9_500, _wallet.Balance);
        }

        [Test]
        public void Fire_IsFree_RemovesTheCombatCharacter_AndFreesThePlace()
        {
            GuardRecord a = Hire();
            GuardRecord b = Hire();
            long before = _wallet.Balance;
            Assert.AreEqual(GuardResult.Success, _hiring.TryFire(a.Id));
            Assert.AreEqual(before, _wallet.Balance, "free, nothing paid back");
            Assert.IsFalse(_hiring.Contains(a.Id));
            Assert.IsFalse(_combat.Contains(a.Id));
            Assert.AreEqual(1, _fired.Count);
            Assert.AreEqual(a.Id, _fired[0].GuardId);
            Assert.AreEqual(GuardResult.NotFound, _hiring.TryFire(a.Id), "already gone");
            Assert.AreEqual(0, Hire().Place, "the freed place is used again");
            Assert.AreEqual(1, b.Place);
            Assert.AreNotEqual(a.Id, _hiring.Guards[1].Id, "ids are never reused");
        }

        [Test]
        public void Wages_AtMidnight_OncePerDay()
        {
            Hire();
            Hire();
            _reasons.Clear();
            long before = _wallet.Balance;
            Assert.IsTrue(_payroll.OnDayStarted(2), "midnight after day 1");
            Assert.AreEqual(before - 240, _wallet.Balance, "$120 x 2");
            CollectionAssert.AreEqual(new[] { GuardPayroll.DailyReason, GuardPayroll.DailyReason }, _reasons);
            Assert.IsFalse(_payroll.OnDayStarted(2), "the same day again pays nothing");
            Assert.IsFalse(_payroll.OnDayStarted(1));
            Assert.AreEqual(before - 240, _wallet.Balance);
        }

        [Test]
        public void ShortOfMoney_OwedAndUnpaid_PaidFirstNextMidnight_DroppedWhenFired()
        {
            GuardRecord a = Hire();
            GuardRecord b = Hire();
            SetMoney(150);
            Assert.IsTrue(_payroll.OnDayStarted(2));
            Assert.AreEqual(30, _wallet.Balance, "the first guard is paid");
            Assert.IsFalse(_payroll.IsUnpaid(a.Id));
            Assert.IsTrue(_payroll.IsUnpaid(b.Id), "the second could not be paid");
            Assert.AreEqual(120, _payroll.Owed(b.Id));
            Assert.AreEqual(120, _payroll.TotalOwed);

            SetMoney(1000);
            Assert.IsTrue(_payroll.OnDayStarted(3));
            CollectionAssert.AreEqual(new[] { GuardPayroll.BackPayReason, GuardPayroll.DailyReason, GuardPayroll.DailyReason }, _reasons,
                "owed wages first");
            Assert.AreEqual(1000 - 360, _wallet.Balance);
            Assert.IsFalse(_payroll.IsUnpaid(b.Id));

            SetMoney(0);
            Assert.IsTrue(_payroll.OnDayStarted(4));
            Assert.AreEqual(240, _payroll.TotalOwed);
            Assert.AreEqual(GuardResult.Success, _hiring.TryFire(b.Id));
            Assert.AreEqual(0, _payroll.Owed(b.Id), "a fired guard's owed wages are gone");
            Assert.AreEqual(120, _payroll.TotalOwed);
        }

        [Test]
        public void NewGame_NoGuards_NothingOwed()
        {
            GuardRecord a = Hire();
            SetMoney(0);
            _payroll.OnDayStarted(2);
            Assert.IsTrue(_payroll.IsUnpaid(a.Id));
            _hiring.ResetToNewGame();
            _payroll.ResetToNewGame();
            Assert.AreEqual(0, _hiring.Count);
            Assert.AreEqual(0, _combat.Count, "the combat characters are taken out too");
            Assert.AreEqual(0, _payroll.TotalOwed);
        }

        [Test]
        public void Rules_AndTexts()
        {
            var errors = new List<string>();
            Assert.IsTrue(Rules.IsValid(errors));
            Assert.IsFalse(new GuardRules(500, 120, 0, 15f).IsValid(errors));
            Assert.IsFalse(new GuardRules(-1, 120, 4, 15f).IsValid(errors));
            Assert.IsFalse(new GuardRules(500, 120, 4, 0f).IsValid(errors));

            Assert.AreEqual("Guards 1 / 4", GuardFormat.CountText(1, 4));
            Assert.AreEqual("15 m around the post", GuardFormat.ZoneText(15f));
            Assert.AreEqual("$120 / day each", GuardFormat.WageText(120));
            Assert.AreEqual("Hire guard $500", GuardFormat.HireText(GuardResult.Success, Rules));
            Assert.AreEqual("All 4 places taken", GuardFormat.HireText(GuardResult.Full, Rules));
            Assert.AreEqual("Need $500", GuardFormat.HireText(GuardResult.NotEnoughMoney, Rules));
            Assert.AreEqual("100/100 · Patrolling", GuardFormat.RowInfo(100, 100, GuardMode.Patrolling, false));
            Assert.AreEqual("50/100 · Unpaid", GuardFormat.RowInfo(50, 100, GuardMode.Patrolling, true));
            Assert.AreEqual("Fire Gus Brooks?", GuardFormat.ConfirmFireText("Gus Brooks"));
            Assert.AreEqual("Hired guard Gus Brooks (-$500)", GuardFormat.HiredText("Gus Brooks", 500));
            Assert.AreEqual("Fired guard Gus Brooks", GuardFormat.FiredText("Gus Brooks"));
        }
    }
}
