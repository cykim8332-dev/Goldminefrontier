using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Hiring and firing guards (STEP 100 — developer decisions: hire in the guard post window for $500, at most 4, firing is free
    /// and gives nothing back). The only place guards are hired or fired, and the list of hired guards.
    /// Hire: check (free place, money) → pay once with a new transaction id ("hire.guard") → make the combat character from the
    /// guard card (Guard#n, full health) → record name, wage and the first free place → one <see cref="GuardHiredEvent"/>; if the
    /// character cannot be made the money is paid back. Fire: remove the record and the combat character → one
    /// <see cref="GuardFiredEvent"/>. A hire or fire started from inside another one's events is refused (Busy).
    /// (경비원 고용·해고 거래의 유일한 곳: 검사 → 고용비 한 번 → 전투 캐릭터 → 기록 → 알림. 해고는 무료)
    /// </summary>
    public sealed class GuardHiring
    {
        public const string PaymentReason = "hire.guard";
        public const string RefundReason = "hire.guard.refund";

        private const string LogCategory = "Workers";

        private readonly CombatRoster _combat;
        private readonly CombatantDefinition _card;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<string> _nextName;
        private readonly EventBus _events;
        private readonly List<GuardRecord> _guards = new List<GuardRecord>();
        private bool _busy;

        /// <param name="nextName">Gives the name of the next guard.</param>
        /// <param name="events">Bus for the hire and fire events (may be null in tests).</param>
        public GuardHiring(CombatRoster combat, CombatantDefinition guardCard, GuardRules rules, Wallet wallet, Func<GameId> newTransactionId,
            Func<string> nextName, EventBus events)
        {
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _card = guardCard ?? throw new ArgumentNullException(nameof(guardCard));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _nextName = nextName ?? throw new ArgumentNullException(nameof(nextName));
            _events = events;
            var errors = new List<string>();
            if (!rules.IsValid(errors))
            {
                throw new ArgumentException(string.Join(" ", errors), nameof(rules));
            }
            if (guardCard.Faction != CombatFaction.Ally)
            {
                throw new ArgumentException("The guard card must be on the ally side.", nameof(guardCard));
            }
            Rules = rules;
        }

        public GuardRules Rules { get; }

        public int Count => _guards.Count;

        /// <summary>The hired guards in hiring order.</summary>
        public IReadOnlyList<GuardRecord> Guards => _guards;

        public bool HasFreePlace => _guards.Count < Rules.MaxGuards;

        public bool Contains(GameId guardId) => Find(guardId) != null;

        public bool TryGet(GameId guardId, out GuardRecord guard)
        {
            guard = Find(guardId);
            return guard != null;
        }

        /// <summary>True when a hired guard already has this name.</summary>
        public bool HasGuardNamed(string name)
        {
            foreach (GuardRecord g in _guards)
            {
                if (g.Name == name)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>What <see cref="TryHire"/> would answer now, changing nothing (for the button).</summary>
        public GuardResult CheckHire()
        {
            if (_busy)
            {
                return GuardResult.Busy;
            }
            if (!HasFreePlace)
            {
                return GuardResult.Full;
            }
            if (Rules.HireCost > 0 && !_wallet.CanAfford(Rules.HireCost))
            {
                return GuardResult.NotEnoughMoney;
            }
            return GuardResult.Success;
        }

        /// <summary>Hires one guard. Anything but Success changes nothing.</summary>
        public GuardResult TryHire(out GuardRecord guard)
        {
            guard = null;
            GuardResult check = CheckHire();
            if (check != GuardResult.Success)
            {
                return check;
            }
            _busy = true;
            try
            {
                GameId transactionId = GameId.None;
                if (Rules.HireCost > 0)
                {
                    transactionId = _newTransactionId();
                    MoneyResult paid = _wallet.TrySpend(transactionId, Rules.HireCost, PaymentReason);
                    if (paid != MoneyResult.Success)
                    {
                        return paid == MoneyResult.InsufficientFunds ? GuardResult.NotEnoughMoney : GuardResult.PaymentFailed;
                    }
                }
                if (!_combat.TryAdd(_card, out CombatUnit unit))
                {
                    GameLog.Error(LogCategory, "Paid for a guard but could not make its combat character; paying it back.");
                    if (Rules.HireCost > 0)
                    {
                        _wallet.TryAdd(_newTransactionId(), Rules.HireCost, RefundReason);
                    }
                    return GuardResult.AddFailed;
                }
                guard = new GuardRecord(unit.Id, _nextName() ?? "Guard", Rules.DailyWage, FirstFreePlace());
                _guards.Add(guard);
                GameLog.Info(LogCategory, "Hired guard " + guard.Name + " as " + guard.Id + " for $" + Rules.HireCost + ".");
                _events?.Publish(new GuardHiredEvent(guard.Id, guard.Name, Rules.HireCost, transactionId));
                return GuardResult.Success;
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary>Fires a guard (free, nothing paid back). Anything but Success changes nothing.</summary>
        public GuardResult TryFire(GameId guardId)
        {
            if (_busy)
            {
                return GuardResult.Busy;
            }
            GuardRecord guard = Find(guardId);
            if (guard == null)
            {
                return GuardResult.NotFound;
            }
            _busy = true;
            try
            {
                _guards.Remove(guard);
                _combat.Remove(guard.Id);
                GameLog.Info(LogCategory, "Fired guard " + guard.Name + " " + guard.Id + ".");
                _events?.Publish(new GuardFiredEvent(guard.Id, guard.Name));
                return GuardResult.Success;
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary>Puts a saved guard back on the list (STEP 107 loading; its combat character must be back already). No event, no payment.</summary>
        public void AddRestored(GameId id, string name, long dailyWage, int place)
        {
            _guards.Add(new GuardRecord(id, name, dailyWage, place));
        }

        /// <summary>A new game: no guards (their combat characters are taken out too).</summary>
        public void ResetToNewGame()
        {
            foreach (GuardRecord g in _guards)
            {
                _combat.Remove(g.Id);
            }
            _guards.Clear();
        }

        private GuardRecord Find(GameId guardId)
        {
            foreach (GuardRecord g in _guards)
            {
                if (g.Id == guardId)
                {
                    return g;
                }
            }
            return null;
        }

        private int FirstFreePlace()
        {
            for (int place = 0; place < Rules.MaxGuards; place++)
            {
                bool taken = false;
                foreach (GuardRecord g in _guards)
                {
                    if (g.Place == place)
                    {
                        taken = true;
                        break;
                    }
                }
                if (!taken)
                {
                    return place;
                }
            }
            return _guards.Count;
        }
    }
}
