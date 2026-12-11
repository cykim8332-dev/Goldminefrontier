using System;
using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// What every hired miner is doing (STEP 063) — one <see cref="StateMachine{TState}"/> per worker, so a miner is always in
    /// exactly one <see cref="MinerActivity"/>. The only place miner activities change. Allowed changes:
    /// Idle → Moving / Resting; Moving → Idle / Mining / Driving / Resting; Mining → Finishing / Resting; Driving → Finishing / Resting (STEP 072);
    /// Finishing → Idle (by itself after <see cref="FinishingMinutes"/> game minutes); Resting → Idle / Mining / Driving (STEP 072: an operator drives again after resting inside).
    /// STEP 066 (developer decision): a tired miner rests right at its work spot and mines again from there (Mining ⇄ Resting).
    /// Developer decisions: a miner owed wages cannot start Mining or Driving, and stops (forced to Idle) at the payday that
    /// leaves it unpaid; activities are not saved — after loading every miner starts Idle (<see cref="ResetToRoster"/>).
    /// New workers start Idle; fired workers are forgotten.
    /// (광부 상태: 광부마다 상태 하나, 허용된 전환만, 밀린 급여 광부는 일 시작 거부·하던 일 멈춤, 불러오면 모두 대기)
    /// </summary>
    public sealed class MinerActivities : IDisposable
    {
        /// <summary>Game minutes a miner spends wrapping up before it is Idle again (MVP temporary value).</summary>
        public const int FinishingMinutes = 5;

        private const string LogCategory = "Workers";

        private readonly WorkerRoster _roster;
        private readonly Func<GameId, bool> _isUnpaid;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, Entry> _entries = new Dictionary<GameId, Entry>();
        private readonly List<GameId> _scratch = new List<GameId>();

        public MinerActivities(WorkerRoster roster, Func<GameId, bool> isUnpaid, EventBus events)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _isUnpaid = isUnpaid ?? (id => false);
            _events = events;
            _events?.Subscribe<WorkerChangedEvent>(OnWorkerChanged);
            _events?.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
            _events?.Subscribe<PayrollPaidEvent>(OnPayrollPaid);
            ResetToRoster();
        }

        public void Dispose()
        {
            _events?.Unsubscribe<WorkerChangedEvent>(OnWorkerChanged);
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
            _events?.Unsubscribe<PayrollPaidEvent>(OnPayrollPaid);
            _entries.Clear();
        }

        /// <summary>True for the work states (Mining, Driving) — the ones an unpaid miner may not start.</summary>
        public static bool IsWork(MinerActivity activity) => activity == MinerActivity.Mining || activity == MinerActivity.Driving;

        /// <summary>True when the miner rules allow changing <paramref name="from"/> → <paramref name="to"/>.</summary>
        public static bool IsAllowed(MinerActivity from, MinerActivity to) => Rules.IsAllowed(from, to);

        // The rule table (a machine nobody uses, only asked).
        private static readonly StateMachine<MinerActivity> Rules = NewMachine();

        /// <summary>What the worker is doing; Idle for anybody not hired.</summary>
        public MinerActivity Get(GameId workerId) => TryGetEntry(workerId, out Entry entry) ? entry.Machine.Current : MinerActivity.Idle;

        /// <summary>Game minutes left of Finishing (0 when not finishing).</summary>
        public int FinishingMinutesLeft(GameId workerId) =>
            TryGetEntry(workerId, out Entry entry) && entry.Machine.Current == MinerActivity.Finishing ? entry.MinutesLeft : 0;

        /// <summary>How many hired miners are doing <paramref name="activity"/> now.</summary>
        public int Count(MinerActivity activity)
        {
            int count = 0;
            foreach (GameId id in _roster.WorkerIds)
            {
                if (Get(id) == activity)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>What would happen if <see cref="TryChange"/> were asked now (nothing changes).</summary>
        public MinerActivityResult Check(GameId workerId, MinerActivity to)
        {
            if (!TryGetEntry(workerId, out Entry entry))
            {
                return MinerActivityResult.UnknownWorker;
            }
            if (entry.Machine.IsChanging)
            {
                return MinerActivityResult.Busy;
            }
            if (!entry.Machine.IsAllowed(entry.Machine.Current, to))
            {
                return MinerActivityResult.NotAllowed;
            }
            if (IsWork(to) && _isUnpaid(workerId))
            {
                return MinerActivityResult.Unpaid;
            }
            return MinerActivityResult.Success;
        }

        /// <summary>Changes what the miner is doing when the rules allow it; otherwise nothing changes.</summary>
        public MinerActivityResult TryChange(GameId workerId, MinerActivity to)
        {
            MinerActivityResult check = Check(workerId, to);
            if (check != MinerActivityResult.Success)
            {
                if (check != MinerActivityResult.Unpaid)
                {
                    GameLog.Warning(LogCategory, "Refused miner " + workerId + " " + Get(workerId) + " -> " + to + ": " + check + ".");
                }
                return check;
            }
            _entries[workerId].Machine.TryChange(to);
            return MinerActivityResult.Success;
        }

        /// <summary>
        /// Emergency stop: the miner drops whatever it is doing and is Idle at once (unpaid, a job taken away). Returns false when
        /// not hired, already Idle, or its previous change is still being announced.
        /// </summary>
        public bool Stop(GameId workerId)
        {
            return TryGetEntry(workerId, out Entry entry) && entry.Machine.Force(MinerActivity.Idle);
        }

        /// <summary>
        /// Every hired miner Idle, nobody else (a new game or after loading — developer decision: activities are not saved).
        /// No events: nothing was doing anything yet.
        /// </summary>
        public void ResetToRoster()
        {
            _entries.Clear();
            foreach (GameId id in _roster.WorkerIds)
            {
                _entries.Add(id, new Entry(id, this));
            }
        }

        // Hired workers that were added without an event (roster loaded) get an Idle entry; fired ones are forgotten.
        private bool TryGetEntry(GameId workerId, out Entry entry)
        {
            if (!_roster.Contains(workerId))
            {
                _entries.Remove(workerId);
                entry = null;
                return false;
            }
            if (!_entries.TryGetValue(workerId, out entry))
            {
                entry = new Entry(workerId, this);
                _entries.Add(workerId, entry);
            }
            return true;
        }

        private void OnWorkerChanged(WorkerChangedEvent e)
        {
            if (e.Change == WorkerChange.Added)
            {
                _entries.Remove(e.WorkerId);
                TryGetEntry(e.WorkerId, out _);
            }
            else if (e.Change == WorkerChange.Removed)
            {
                _entries.Remove(e.WorkerId);
            }
        }

        // Finishing counts down in game minutes, so it follows game speed and stops while paused.
        private void OnMinutePassed(GameMinutePassedEvent e)
        {
            _scratch.Clear();
            foreach (KeyValuePair<GameId, Entry> pair in _entries)
            {
                if (pair.Value.Machine.Current == MinerActivity.Finishing && --pair.Value.MinutesLeft <= 0)
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (GameId id in _scratch)
            {
                TryChange(id, MinerActivity.Idle);
            }
        }

        // Developer decision (STEP 060/063): a miner left unpaid at payday stops working at once.
        private void OnPayrollPaid(PayrollPaidEvent e)
        {
            _scratch.Clear();
            foreach (KeyValuePair<GameId, Entry> pair in _entries)
            {
                if (IsWork(pair.Value.Machine.Current) && _isUnpaid(pair.Key))
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (GameId id in _scratch)
            {
                if (Stop(id))
                {
                    GameLog.Info(LogCategory, "Miner " + id + " stopped work: wages unpaid.");
                }
            }
        }

        private static StateMachine<MinerActivity> NewMachine()
        {
            return new StateMachine<MinerActivity>(MinerActivity.Idle)
                .Allow(MinerActivity.Idle, MinerActivity.Moving, MinerActivity.Resting)
                .Allow(MinerActivity.Moving, MinerActivity.Idle, MinerActivity.Mining, MinerActivity.Driving, MinerActivity.Resting)
                .Allow(MinerActivity.Mining, MinerActivity.Finishing, MinerActivity.Resting)
                .Allow(MinerActivity.Driving, MinerActivity.Finishing, MinerActivity.Resting) // STEP 072: an operator rests inside its machine
                .Allow(MinerActivity.Finishing, MinerActivity.Idle)
                .Allow(MinerActivity.Resting, MinerActivity.Idle, MinerActivity.Mining, MinerActivity.Driving);
        }

        private sealed class Entry
        {
            public Entry(GameId workerId, MinerActivities owner)
            {
                Machine = NewMachine();
                Machine.Changed += (from, to, forced) =>
                {
                    MinutesLeft = to == MinerActivity.Finishing ? FinishingMinutes : 0;
                    owner._events?.Publish(new MinerActivityChangedEvent(workerId, from, to, forced));
                };
            }

            public StateMachine<MinerActivity> Machine { get; }

            public int MinutesLeft { get; set; }
        }
    }
}
