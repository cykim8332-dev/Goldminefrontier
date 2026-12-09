using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The hiring market (STEP 056, developer decisions): the candidates the player can hire right now.
    /// - At most <see cref="Size"/> candidates (4). A new game starts with a full list.
    /// - Every <see cref="RefreshDays"/> game days (1), at midnight, the whole list is replaced with new candidates.
    /// - A hired candidate is removed (<see cref="TryRemoveCandidate"/>, STEP 057); its place stays empty until the next new list.
    /// - No duplicates: every candidate has its own never-reused Candidate id, and no two candidates on the list — or a candidate
    ///   and a hired worker — share a name (a clashing candidate is made again).
    /// - Same seed, same lists. The random state is saved, so loading a save continues the exact same sequence.
    /// Saved as section "workers.recruitment".
    /// (채용 시장: 후보 4명, 매일 자정 새 목록, 채용된 자리는 다음 갱신까지 빈자리, 이름·ID 중복 없음, 저장 구역 workers.recruitment)
    /// </summary>
    public sealed class RecruitmentMarket : ISaveable
    {
        /// <summary>How many times one place is retried when a new candidate's name is already used.</summary>
        public const int MaxTriesPerPlace = 50;

        private const string LogCategory = "Workers";

        private readonly CandidateGenerator _generator;
        private readonly Func<GameId> _newCandidateId;
        private readonly Func<ulong> _newSeed;
        private readonly Func<int> _currentDay;
        private readonly Func<string, bool> _isNameHired;
        private readonly Func<string, WorkerTypeDefinition> _findType;
        private readonly EventBus _events;
        private readonly List<WorkerCandidate> _candidates = new List<WorkerCandidate>();
        private GameRandom _random;

        /// <param name="generator">Makes the candidates.</param>
        /// <param name="size">Candidates per list, 1..<see cref="WorkerRulesDefinition.MaxCandidateCount"/>.</param>
        /// <param name="refreshDays">Game days between new lists, 1..<see cref="WorkerRulesDefinition.MaxMarketRefreshDays"/>.</param>
        /// <param name="newCandidateId">Issues new Candidate ids.</param>
        /// <param name="newSeed">Gives the random seed of a new game.</param>
        /// <param name="currentDay">Today's game day (1 = the first day).</param>
        /// <param name="isNameHired">True when a hired worker already has this name (null = no check).</param>
        /// <param name="findType">Finds a worker type card by its key when loading a save.</param>
        /// <param name="events">Bus for <see cref="RecruitmentChangedEvent"/> (may be null in tests).</param>
        public RecruitmentMarket(CandidateGenerator generator, int size, int refreshDays, Func<GameId> newCandidateId, Func<ulong> newSeed,
            Func<int> currentDay, Func<string, bool> isNameHired, Func<string, WorkerTypeDefinition> findType, EventBus events)
        {
            if (size < 1 || size > WorkerRulesDefinition.MaxCandidateCount)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Use 1 to " + WorkerRulesDefinition.MaxCandidateCount + " candidates.");
            }
            if (refreshDays < 1 || refreshDays > WorkerRulesDefinition.MaxMarketRefreshDays)
            {
                throw new ArgumentOutOfRangeException(nameof(refreshDays), "Use 1 to " + WorkerRulesDefinition.MaxMarketRefreshDays + " days.");
            }
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));
            _newCandidateId = newCandidateId ?? throw new ArgumentNullException(nameof(newCandidateId));
            _newSeed = newSeed ?? throw new ArgumentNullException(nameof(newSeed));
            _currentDay = currentDay ?? throw new ArgumentNullException(nameof(currentDay));
            _isNameHired = isNameHired ?? (name => false);
            _findType = findType ?? throw new ArgumentNullException(nameof(findType));
            _events = events;
            Size = size;
            RefreshDays = refreshDays;
            ResetToNewGame();
        }

        public string SaveKey => "workers.recruitment";

        public int SaveDataVersion => 1;

        // ---------- Queries ----------

        /// <summary>The most candidates a list holds.</summary>
        public int Size { get; }

        /// <summary>Game days between two new lists.</summary>
        public int RefreshDays { get; }

        /// <summary>Candidates on the list now (fewer than <see cref="Size"/> after hiring).</summary>
        public int Count => _candidates.Count;

        /// <summary>The candidates in list order.</summary>
        public IReadOnlyList<WorkerCandidate> Candidates => _candidates;

        /// <summary>The game day whose midnight brings the next new list.</summary>
        public int NextRefreshDay { get; private set; }

        /// <summary>The random state (saved so the next lists stay the same after loading).</summary>
        public ulong RandomState => _random.State;

        public bool TryGet(GameId candidateId, out WorkerCandidate candidate)
        {
            int index = IndexOf(candidateId);
            candidate = index >= 0 ? _candidates[index] : null;
            return candidate != null;
        }

        // ---------- Changes ----------

        /// <summary>
        /// Called at the start of each game day: makes a new list when <paramref name="day"/> has reached
        /// <see cref="NextRefreshDay"/> (also after time jumped past it). Returns true when the list was replaced.
        /// </summary>
        public bool OnDayStarted(int day)
        {
            if (day < NextRefreshDay)
            {
                return false;
            }
            Refresh(day);
            return true;
        }

        /// <summary>Takes a candidate off the list (hired, STEP 057). Its place stays empty until the next new list.</summary>
        public bool TryRemoveCandidate(GameId candidateId)
        {
            int index = IndexOf(candidateId);
            if (index < 0)
            {
                return false;
            }
            _candidates.RemoveAt(index);
            Publish(RecruitmentChange.CandidateRemoved, candidateId);
            return true;
        }

        private void Refresh(int day)
        {
            Fill();
            NextRefreshDay = (int)Math.Min(int.MaxValue, (long)day + RefreshDays);
            Publish(RecruitmentChange.Refreshed, GameId.None);
        }

        // Replaces the list with Size new candidates whose names are not on the list and not used by a hired worker.
        private void Fill()
        {
            _candidates.Clear();
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int place = 0; place < Size; place++)
            {
                bool added = false;
                for (int attempt = 0; attempt < MaxTriesPerPlace && !added; attempt++)
                {
                    WorkerCandidate candidate = _generator.Generate(_random, _newCandidateId());
                    if (!names.Contains(candidate.Name) && !_isNameHired(candidate.Name))
                    {
                        names.Add(candidate.Name);
                        _candidates.Add(candidate);
                        added = true;
                    }
                }
                if (!added)
                {
                    GameLog.Warning(LogCategory, "Could not find an unused candidate name after " + MaxTriesPerPlace + " tries; the list has "
                        + _candidates.Count + " of " + Size + " candidates.");
                    return;
                }
            }
        }

        private int IndexOf(GameId candidateId)
        {
            for (int i = 0; i < _candidates.Count; i++)
            {
                if (_candidates[i].Id == candidateId)
                {
                    return i;
                }
            }
            return -1;
        }

        private void Publish(RecruitmentChange change, GameId candidateId)
        {
            _events?.Publish(new RecruitmentChangedEvent(change, candidateId, _candidates.Count, NextRefreshDay));
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new RecruitmentSaveData
            {
                randomState = unchecked((long)_random.State),
                nextRefreshDay = NextRefreshDay,
            };
            foreach (WorkerCandidate c in _candidates)
            {
                data.candidates.Add(new CandidateSaveData
                {
                    id = c.Id.Value,
                    name = c.Name,
                    typeId = c.Type.DefinitionId,
                    strength = c.Stats.Strength,
                    endurance = c.Stats.Endurance,
                    skill = c.Stats.Skill,
                    technique = c.Stats.Technique,
                    dailySalary = c.DailySalary,
                    hireCost = c.HireCost,
                });
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error, out _);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out List<WorkerCandidate> candidates, out string error, out RecruitmentSaveData data))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            _candidates.Clear();
            _candidates.AddRange(candidates);
            _random = new GameRandom(unchecked((ulong)data.randomState));
            NextRefreshDay = data.nextRefreshDay;
            Publish(RecruitmentChange.Restored, GameId.None);
        }

        /// <summary>New game: a new random seed and a full list for today.</summary>
        public void ResetToNewGame()
        {
            _random = new GameRandom(_newSeed());
            Refresh(Math.Max(1, _currentDay()));
        }

        private bool TryParse(string json, int version, out List<WorkerCandidate> candidates, out string error, out RecruitmentSaveData data)
        {
            candidates = null;
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported recruitment data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Recruitment data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<RecruitmentSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Recruitment data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Recruitment data is missing.";
                return false;
            }
            if (data.nextRefreshDay < 1)
            {
                error = "Next refresh day " + data.nextRefreshDay + " is invalid.";
                return false;
            }
            data.candidates = data.candidates ?? new List<CandidateSaveData>();
            if (data.candidates.Count > Size)
            {
                error = "The market holds " + data.candidates.Count + " candidates, more than " + Size + ".";
                return false;
            }
            var ids = new HashSet<long>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<WorkerCandidate>();
            foreach (CandidateSaveData c in data.candidates)
            {
                if (c == null)
                {
                    error = "A candidate entry is empty.";
                    return false;
                }
                if (c.id <= 0 || !ids.Add(c.id))
                {
                    error = "Candidate id " + c.id + " is invalid or used twice.";
                    return false;
                }
                if (c.name == null || !names.Add(c.name))
                {
                    error = "Candidate " + c.id + " has no name or the same name as another candidate.";
                    return false;
                }
                WorkerTypeDefinition type = _findType(c.typeId);
                if (type == null)
                {
                    error = "Candidate " + c.id + " uses an unknown worker type '" + c.typeId + "'.";
                    return false;
                }
                var candidate = new WorkerCandidate(new GameId(EntityKind.Candidate, c.id), c.name, type,
                    new WorkerStats(c.strength, c.endurance, c.skill, c.technique), c.dailySalary, c.hireCost);
                if (!candidate.IsValid)
                {
                    error = "Candidate " + c.id + " has an invalid name, stats, salary or hire cost.";
                    return false;
                }
                list.Add(candidate);
            }
            candidates = list;
            error = null;
            return true;
        }
    }
}
