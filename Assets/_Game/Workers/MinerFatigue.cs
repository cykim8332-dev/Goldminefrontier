using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Fatigue and automatic rest (STEP 066, developer decisions). Every game minute:
    /// - a Mining (or Driving) miner gets more tired — slower with more endurance (<see cref="FatigueRules.GainPerMinute"/>);
    /// - a Resting or Idle miner recovers (<see cref="FatigueRules.RecoveryPerMinute"/>); walking and wrapping up change nothing;
    /// - a Mining miner that reaches the rest point rests right at its work spot, keeping its job;
    /// - a Resting miner that recovers to the resume point mines again at once (or is Idle when its job is gone).
    /// The rest and resume points are far apart, so a miner never flips between work and rest every minute.
    /// Fatigue itself is stored in the roster (whole percent, changed only through <see cref="WorkerRoster.TryChangeFatigue"/>);
    /// the part below one percent is kept here and not saved (less than 1%).
    /// (피로·자동 휴식: 채굴 중 피로 증가(지구력), 휴식·대기 중 회복, 80%면 그 자리에서 휴식, 20%면 다시 채굴)
    /// </summary>
    public sealed class MinerFatigue : IDisposable
    {
        private const string LogCategory = "Workers";

        private readonly WorkerRoster _roster;
        private readonly MinerActivities _activities;
        private readonly MinerJobs _jobs;
        private readonly FatigueRules _rules;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, long> _fine = new Dictionary<GameId, long>();
        private readonly List<GameId> _scratch = new List<GameId>();

        public MinerFatigue(WorkerRoster roster, MinerActivities activities, MinerJobs jobs, FatigueRules rules, EventBus events)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _activities = activities ?? throw new ArgumentNullException(nameof(activities));
            _jobs = jobs ?? throw new ArgumentNullException(nameof(jobs));
            if (!rules.IsValid)
            {
                throw new ArgumentException("Miner fatigue needs valid rules.", nameof(rules));
            }
            _rules = rules;
            _events = events;
            _events?.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
        }

        public FatigueRules Rules => _rules;

        /// <summary>
        /// STEP 072: true for a miner with a driver seat (set by the worker system). A tired operator rests inside its machine and
        /// drives again when rested.
        /// </summary>
        public Func<GameId, bool> IsOperator { get; set; }

        public void Dispose()
        {
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
            _fine.Clear();
        }

        /// <summary>Fatigue in fine units (1/<see cref="FatigueRules.Scale"/> percent); follows the roster when it was changed elsewhere.</summary>
        public long FineFatigue(GameId workerId)
        {
            if (!_roster.TryGet(workerId, out WorkerState worker))
            {
                _fine.Remove(workerId);
                return 0;
            }
            if (!_fine.TryGetValue(workerId, out long fine) || fine / FatigueRules.Scale != worker.Fatigue)
            {
                fine = worker.Fatigue * FatigueRules.Scale; // new, loaded, or changed by someone else
                _fine[workerId] = fine;
            }
            return fine;
        }

        /// <summary>Forgets the parts below one percent (new game, after loading).</summary>
        public void ResetToRoster() => _fine.Clear();

        /// <summary>One game minute for every hired miner (public for tests; normally called by the game clock event).</summary>
        public void PassMinute()
        {
            _scratch.Clear();
            _scratch.AddRange(_roster.WorkerIds);
            foreach (GameId id in _scratch)
            {
                if (_roster.TryGet(id, out WorkerState worker))
                {
                    Tick(id, worker);
                }
            }
        }

        private void OnMinutePassed(GameMinutePassedEvent e) => PassMinute();

        private void Tick(GameId id, WorkerState worker)
        {
            MinerActivity activity = _activities.Get(id);
            long fine = FineFatigue(id);
            long next = fine;
            if (MinerActivities.IsWork(activity))
            {
                next += _rules.GainPerMinute(worker.Stats.Endurance);
            }
            else if (activity == MinerActivity.Resting || activity == MinerActivity.Idle)
            {
                next -= _rules.RecoveryPerMinute;
            }
            next = Math.Max(WorkerRoster.MinFatigue * FatigueRules.Scale, Math.Min(WorkerRoster.MaxFatigue * FatigueRules.Scale, next));
            if (next != fine)
            {
                _fine[id] = next;
                int delta = (int)(next / FatigueRules.Scale) - worker.Fatigue;
                if (delta != 0)
                {
                    _roster.TryChangeFatigue(id, delta);
                }
            }

            if ((activity == MinerActivity.Mining || activity == MinerActivity.Driving) && next >= _rules.RestAt * FatigueRules.Scale)
            {
                if (_activities.TryChange(id, MinerActivity.Resting) == MinerActivityResult.Success)
                {
                    GameLog.Info(LogCategory, "Miner " + id + " rests at its spot (fatigue " + worker.Fatigue + "%).");
                }
            }
            else if (activity == MinerActivity.Resting && next <= _rules.ResumeAt * FatigueRules.Scale)
            {
                // Back to work right where it rested; with no job left it is simply Idle (and walks back, scene side).
                bool operating = IsOperator != null && IsOperator(id);
                MinerActivity back = operating ? MinerActivity.Driving : _jobs.TryGetJob(id, out _, out _) ? MinerActivity.Mining : MinerActivity.Idle;
                if (_activities.TryChange(id, back) == MinerActivityResult.Success && back != MinerActivity.Idle)
                {
                    GameLog.Info(LogCategory, "Miner " + id + " rested (fatigue " + worker.Fatigue + "%) and mines again.");
                }
            }
        }
    }
}
