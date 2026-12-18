using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// All hired workers and the only place their data changes (STEP 052).
    /// Each worker keeps its own name, stats, salary, experience and fatigue, independent of the others.
    /// Every request is checked first; a refused request changes nothing. Events are published after the change.
    /// Ids of removed workers are never reused, so old references fail safely. Saved as section "workers.roster".
    /// A new game starts with no workers (hiring: STEP 057).
    /// (고용 광부 명부와 광부 데이터 변경의 유일한 곳: 요청 검사 → 변경 → 알림, 저장 구역 workers.roster)
    /// </summary>
    public sealed class WorkerRoster : ISaveable
    {
        public const int MaxNameLength = 24;
        public const int MinFatigue = 0;
        public const int MaxFatigue = 100;

        /// <summary>Experience never grows past this (keeps sums far from overflow).</summary>
        public const long MaxExperience = 1_000_000_000;

        /// <summary>A worker's mined record never grows past this, kg (STEP 067).</summary>
        public const long MaxMinedKilograms = 1_000_000_000_000;

        private const string LogCategory = "Workers";

        private readonly EventBus _events;
        private readonly Func<GameId> _newWorkerId;
        private readonly Func<string, WorkerTypeDefinition> _findType;
        private EntityRegistry<WorkerState> _workers = new EntityRegistry<WorkerState>(EntityKind.Worker);
        private readonly List<GameId> _ids = new List<GameId>();

        /// <param name="events">Bus for <see cref="WorkerChangedEvent"/> (may be null in tests).</param>
        /// <param name="newWorkerId">Issues new Worker ids.</param>
        /// <param name="findType">Finds a worker type card by its key when loading a save (null if unknown).</param>
        public WorkerRoster(EventBus events, Func<GameId> newWorkerId, Func<string, WorkerTypeDefinition> findType)
        {
            _events = events;
            _newWorkerId = newWorkerId ?? throw new ArgumentNullException(nameof(newWorkerId));
            _findType = findType ?? throw new ArgumentNullException(nameof(findType));
        }

        public string SaveKey => "workers.roster";

        public int SaveDataVersion => 3; // 3 (STEP 114): who the worker looks like. 2 (STEP 067): skill when hired and ore mined. Older versions are still read.

        // ---------- Queries ----------

        public int Count => _ids.Count;

        /// <summary>Worker ids in the order they were added.</summary>
        public IReadOnlyList<GameId> WorkerIds => _ids;

        public bool Contains(GameId workerId) => _workers.Contains(workerId);

        public bool TryGet(GameId workerId, out WorkerState worker) => _workers.TryGet(workerId, out worker);

        /// <summary>Sum of all daily salaries, dollars.</summary>
        public long TotalDailySalary
        {
            get
            {
                long total = 0;
                foreach (WorkerState worker in _workers.All)
                {
                    total += worker.DailySalary;
                }
                return total;
            }
        }

        /// <summary>A valid name: not empty or only spaces, at most <see cref="MaxNameLength"/> characters, no line breaks.</summary>
        public static bool IsValidName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name.Length <= MaxNameLength && name.Trim() == name
                && name.IndexOf('\n') < 0 && name.IndexOf('\r') < 0 && name.IndexOf('\t') < 0;
        }

        /// <summary>True when a hired worker has exactly this name (the hiring market avoids it, STEP 056).</summary>
        public bool HasWorkerNamed(string name)
        {
            foreach (WorkerState worker in _workers.All)
            {
                if (string.Equals(worker.Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsValidFatigue(int fatigue) => fatigue >= MinFatigue && fatigue <= MaxFatigue;

        public static bool IsValidExperience(long experience) => experience >= 0 && experience <= MaxExperience;

        // ---------- Changes ----------

        /// <summary>
        /// Adds a worker made from a valid type card with a new Worker id, no experience and no fatigue.
        /// Refused (nothing added) for an invalid name, card, stats or salary. Hiring rules (cost, limits) come in STEP 057.
        /// </summary>
        public WorkerResult TryAddWorker(WorkerTypeDefinition type, string name, WorkerStats stats, long dailySalary, out GameId workerId)
        {
            workerId = GameId.None;
            WorkerResult check = CheckNewWorker(type, name, stats, dailySalary);
            if (check != WorkerResult.Success)
            {
                GameLog.Warning(LogCategory, "Refused to add worker '" + name + "': " + check + ".");
                return check;
            }
            GameId id = _newWorkerId();
            var worker = new WorkerState(id, name, type, stats, dailySalary, 0, MinFatigue);
            if (!_workers.TryAdd(worker, out string error))
            {
                throw new InvalidOperationException("Could not add worker " + id + ": " + error);
            }
            _ids.Add(id);
            workerId = id;
            Publish(worker, WorkerChange.Added);
            return WorkerResult.Success;
        }

        /// <summary>Removes a worker. Its id is never used again. Dismiss through <see cref="WorkerDismissal"/>, which releases its jobs first (STEP 059).</summary>
        public WorkerResult TryRemoveWorker(GameId workerId)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            _workers.Remove(workerId);
            _ids.Remove(workerId);
            Publish(worker, WorkerChange.Removed);
            return WorkerResult.Success;
        }

        /// <summary>Adds experience points (1 or more). Stops at <see cref="MaxExperience"/>; already there succeeds without change.</summary>
        public WorkerResult TryAddExperience(GameId workerId, long points)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            if (points <= 0)
            {
                return WorkerResult.InvalidAmount;
            }
            long next = points >= MaxExperience - worker.Experience ? MaxExperience : worker.Experience + points;
            if (next == worker.Experience)
            {
                return WorkerResult.Success;
            }
            worker.SetExperience(next);
            Publish(worker, WorkerChange.ExperienceGained);
            return WorkerResult.Success;
        }

        /// <summary>Adds to the worker's mined record (STEP 067), kg (1 or more). Stops at <see cref="MaxMinedKilograms"/>. No event (it changes every game minute; screens read it).</summary>
        public WorkerResult TryAddMined(GameId workerId, long kilograms)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            if (kilograms <= 0)
            {
                return WorkerResult.InvalidAmount;
            }
            worker.SetMined(kilograms >= MaxMinedKilograms - worker.MinedKilograms ? MaxMinedKilograms : worker.MinedKilograms + kilograms);
            return WorkerResult.Success;
        }

        /// <summary>
        /// Raises skill by <paramref name="points"/> (1 or more) through experience (STEP 067), never above <see cref="WorkerStats.Max"/>.
        /// The salary stays as hired (developer decision). Already at the top succeeds without change or event.
        /// </summary>
        public WorkerResult TryGrowSkill(GameId workerId, int points)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            if (points <= 0)
            {
                return WorkerResult.InvalidAmount;
            }
            WorkerStats s = worker.Stats;
            int skill = (int)Math.Min(WorkerStats.Max, (long)s.Skill + points);
            if (skill == s.Skill)
            {
                return WorkerResult.Success;
            }
            worker.SetStats(new WorkerStats(s.Strength, s.Endurance, skill, s.Technique));
            Publish(worker, WorkerChange.SkillGrown);
            return WorkerResult.Success;
        }

        /// <summary>
        /// Raises (positive) or lowers (negative) fatigue, kept within <see cref="MinFatigue"/>..<see cref="MaxFatigue"/>.
        /// A change that hits the limit stops there. No event when nothing changes. 0 is refused.
        /// </summary>
        public WorkerResult TryChangeFatigue(GameId workerId, int delta)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            if (delta == 0)
            {
                return WorkerResult.InvalidAmount;
            }
            long next = Math.Max(MinFatigue, Math.Min(MaxFatigue, (long)worker.Fatigue + delta));
            if (next == worker.Fatigue)
            {
                return WorkerResult.Success;
            }
            worker.SetFatigue((int)next);
            Publish(worker, WorkerChange.FatigueChanged);
            return WorkerResult.Success;
        }

        /// <summary>Sets who the worker looks like (STEP 114). No event: looks change nothing else.</summary>
        public WorkerResult TrySetPerson(GameId workerId, int person)
        {
            if (!_workers.TryGet(workerId, out WorkerState worker))
            {
                return WorkerResult.UnknownWorker;
            }
            if (person < MinerPeople.None || person > MinerPeople.MaxNumber)
            {
                return WorkerResult.InvalidAmount;
            }
            worker.SetPerson(person);
            return WorkerResult.Success;
        }

        /// <summary>What <see cref="TryAddWorker"/> would answer for these values, without adding anyone (hiring checks first, STEP 057).</summary>
        public WorkerResult CanAddWorker(WorkerTypeDefinition type, string name, WorkerStats stats, long dailySalary)
        {
            return CheckNewWorker(type, name, stats, dailySalary);
        }

        private static WorkerResult CheckNewWorker(WorkerTypeDefinition type, string name, WorkerStats stats, long dailySalary)
        {
            if (!IsValidName(name))
            {
                return WorkerResult.InvalidName;
            }
            if (type == null || type.Validate().Count > 0)
            {
                return WorkerResult.InvalidType;
            }
            if (!stats.IsValid)
            {
                return WorkerResult.InvalidStats;
            }
            if (!Money.IsValidAmount(dailySalary))
            {
                return WorkerResult.InvalidSalary;
            }
            return WorkerResult.Success;
        }

        private void Publish(WorkerState worker, WorkerChange change)
        {
            _events?.Publish(new WorkerChangedEvent(worker.Id, change, worker.Experience, worker.Fatigue));
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new WorkerRosterSaveData();
            foreach (GameId id in _ids)
            {
                _workers.TryGet(id, out WorkerState w);
                data.workers.Add(new WorkerSaveData
                {
                    id = id.Value,
                    name = w.Name,
                    typeId = w.DefinitionId,
                    strength = w.Stats.Strength,
                    endurance = w.Stats.Endurance,
                    skill = w.Stats.Skill,
                    technique = w.Stats.Technique,
                    dailySalary = w.DailySalary,
                    experience = w.Experience,
                    fatigue = w.Fatigue,
                    startSkill = w.StartSkill,
                    minedKilograms = w.MinedKilograms,
                    person = w.Person,
                });
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out WorkerRosterSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Clear();
            foreach (WorkerSaveData saved in data.workers)
            {
                var worker = new WorkerState(new GameId(EntityKind.Worker, saved.id), saved.name, _findType(saved.typeId),
                    new WorkerStats(saved.strength, saved.endurance, saved.skill, saved.technique), saved.dailySalary,
                    saved.experience, saved.fatigue, version >= 2 ? saved.startSkill : saved.skill, version >= 2 ? saved.minedKilograms : 0,
                    version >= 3 ? saved.person : MinerPeople.None);
                _workers.TryAdd(worker, out _);
                _ids.Add(worker.Id);
            }
        }

        public void ResetToNewGame()
        {
            Clear();
        }

        // The registry never reuses removed ids, so start a fresh one instead of removing.
        private void Clear()
        {
            _ids.Clear();
            _workers = new EntityRegistry<WorkerState>(EntityKind.Worker);
        }

        private bool TryParse(string json, int version, out WorkerRosterSaveData data, out string error)
        {
            data = null;
            if (version < 1 || version > SaveDataVersion)
            {
                error = "Unsupported worker data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Worker data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<WorkerRosterSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Worker data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Worker data is missing.";
                return false;
            }
            data.workers = data.workers ?? new List<WorkerSaveData>();
            var ids = new HashSet<long>();
            foreach (WorkerSaveData w in data.workers)
            {
                if (w == null)
                {
                    error = "A worker entry is empty.";
                    return false;
                }
                if (w.id <= 0 || !ids.Add(w.id))
                {
                    error = "Worker id " + w.id + " is invalid or used twice.";
                    return false;
                }
                if (!IsValidName(w.name))
                {
                    error = "Worker " + w.id + " has an invalid name.";
                    return false;
                }
                WorkerTypeDefinition type = _findType(w.typeId);
                if (type == null)
                {
                    error = "Worker " + w.id + " uses an unknown worker type '" + w.typeId + "'.";
                    return false;
                }
                if (!new WorkerStats(w.strength, w.endurance, w.skill, w.technique).IsValid)
                {
                    error = "Worker " + w.id + " stats are outside " + WorkerStats.Min + ".." + WorkerStats.Max + ".";
                    return false;
                }
                if (!Money.IsValidAmount(w.dailySalary))
                {
                    error = "Worker " + w.id + " salary " + w.dailySalary + " is invalid.";
                    return false;
                }
                if (!IsValidExperience(w.experience) || !IsValidFatigue(w.fatigue))
                {
                    error = "Worker " + w.id + " experience " + w.experience + " or fatigue " + w.fatigue + " is out of range.";
                    return false;
                }
                if (version >= 2 && (w.startSkill < WorkerStats.Min || w.startSkill > w.skill || w.minedKilograms < 0 || w.minedKilograms > MaxMinedKilograms))
                {
                    error = "Worker " + w.id + " skill when hired " + w.startSkill + " or mined " + w.minedKilograms + " kg is out of range.";
                    return false;
                }
                if (version >= 3 && (w.person < MinerPeople.None || w.person > MinerPeople.MaxNumber))
                {
                    error = "Worker " + w.id + " person number " + w.person + " is out of range.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
