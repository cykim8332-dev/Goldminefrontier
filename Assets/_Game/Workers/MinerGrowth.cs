using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Personal records, experience and growth (STEP 067, developer decisions). Whenever ore is taken from a vein, it is shared
    /// among the miners Mining there by their own rates (largest remainders get the leftover kilograms, so the shares always add
    /// up to the ore taken):
    /// - each share goes on the miner's mined record (<see cref="WorkerRoster.TryAddMined"/>);
    /// - each share earns experience (<see cref="GrowthRules.ExperiencePerTon"/>); an apprentice next to a mentor on the same vein
    ///   earns more (<see cref="GrowthRules.ApprenticeExperiencePercent"/>); parts below one XP are kept here (not saved);
    /// - skill follows experience (<see cref="GrowthRules.SkillFor"/>, capped above the hiring skill); the salary stays.
    /// Better skill raises the mining rate through the normal power calculation (STEP 065).
    /// (개인 생산 기록·경험치·성장: 캔 양을 광부별 비율로 나눔, 1t당 XP, 베테랑 옆 신입 2배, 1,000 XP마다 숙련도 +1(최대 +20))
    /// </summary>
    public sealed class MinerGrowth : IDisposable
    {
        private const string LogCategory = "Workers";
        private const long Percent = 100;
        private const long KilogramsPerTon = 1000;

        private readonly WorkerRoster _roster;
        private readonly OreVeins _veins;
        private readonly MinerActivities _activities;
        private readonly Func<OreVeinState, GameId, long> _rateOf;
        private readonly GrowthRules _rules;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, long> _fineExperience = new Dictionary<GameId, long>();
        private readonly List<GameId> _team = new List<GameId>();
        private readonly List<long> _rates = new List<long>();
        private readonly List<long> _shares = new List<long>();
        private readonly List<long> _remainders = new List<long>();

        /// <param name="rateOf">A miner's mining rate at a vein (permille of the base rate) — its share of the vein's ore.</param>
        public MinerGrowth(WorkerRoster roster, OreVeins veins, MinerActivities activities, Func<OreVeinState, GameId, long> rateOf,
            GrowthRules rules, EventBus events)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _veins = veins ?? throw new ArgumentNullException(nameof(veins));
            _activities = activities ?? throw new ArgumentNullException(nameof(activities));
            _rateOf = rateOf ?? throw new ArgumentNullException(nameof(rateOf));
            if (!rules.IsValid)
            {
                throw new ArgumentException("Miner growth needs valid rules.", nameof(rules));
            }
            _rules = rules;
            _events = events;
            _events?.Subscribe<VeinChangedEvent>(OnVeinChanged);
        }

        public GrowthRules Rules => _rules;

        public void Dispose()
        {
            _events?.Unsubscribe<VeinChangedEvent>(OnVeinChanged);
            _fineExperience.Clear();
        }

        /// <summary>Forgets the parts below one XP (new game, after loading).</summary>
        public void ResetToRoster() => _fineExperience.Clear();

        /// <summary>
        /// Shares <paramref name="kilograms"/> taken from a vein among the miners Mining there (public for tests; normally called when
        /// the vein reports ore taken). Returns how many kilograms were credited (0 when nobody was mining).
        /// </summary>
        public long Credit(GameId veinId, long kilograms)
        {
            if (kilograms <= 0 || !_veins.TryGet(veinId, out OreVeinState vein))
            {
                return 0;
            }
            _team.Clear();
            _rates.Clear();
            long total = 0;
            bool mentor = false;
            foreach (GameId id in vein.WorkerIds)
            {
                if (_activities.Get(id) != MinerActivity.Mining || !_roster.TryGet(id, out WorkerState worker))
                {
                    continue;
                }
                long rate = _rateOf(vein, id);
                if (rate <= 0)
                {
                    continue;
                }
                _team.Add(id);
                _rates.Add(rate);
                total += rate;
                mentor |= _rules.IsMentor(worker.Stats.Skill);
            }
            if (total <= 0)
            {
                return 0;
            }

            // Shares by rate; the kilograms left by rounding down go to the largest remainders (earlier miner first on a tie).
            _shares.Clear();
            _remainders.Clear();
            long given = 0;
            for (int i = 0; i < _team.Count; i++)
            {
                long share = kilograms * _rates[i] / total;
                _shares.Add(share);
                _remainders.Add(kilograms * _rates[i] % total);
                given += share;
            }
            for (long left = kilograms - given; left > 0; left--)
            {
                int best = 0;
                for (int i = 1; i < _team.Count; i++)
                {
                    if (_remainders[i] > _remainders[best])
                    {
                        best = i;
                    }
                }
                _shares[best]++;
                _remainders[best] = -1;
            }

            for (int i = 0; i < _team.Count; i++)
            {
                if (_shares[i] > 0)
                {
                    Reward(_team[i], _shares[i], mentor);
                }
            }
            return kilograms;
        }

        private void Reward(GameId id, long kilograms, bool mentorOnVein)
        {
            if (!_roster.TryGet(id, out WorkerState worker))
            {
                return;
            }
            _roster.TryAddMined(id, kilograms);

            long percent = mentorOnVein && _rules.IsApprentice(worker.Stats.Skill) ? _rules.ApprenticeExperiencePercent : Percent;
            _fineExperience.TryGetValue(id, out long fine);
            fine += kilograms * _rules.ExperiencePerTon * percent;
            long points = fine / (KilogramsPerTon * Percent);
            _fineExperience[id] = fine % (KilogramsPerTon * Percent);
            if (points > 0)
            {
                _roster.TryAddExperience(id, points);
            }

            int target = _rules.SkillFor(worker.StartSkill, worker.Experience);
            if (target > worker.Stats.Skill)
            {
                int before = worker.Stats.Skill;
                if (_roster.TryGrowSkill(id, target - before) == WorkerResult.Success)
                {
                    GameLog.Info(LogCategory, worker.Name + " grew more skilled: " + before + " -> " + worker.Stats.Skill + " (XP " + worker.Experience + ").");
                }
            }
        }

        private void OnVeinChanged(VeinChangedEvent e)
        {
            // STEP 071: ore dug by an excavator is not the miners' work (developer decision: miners get only their own share).
            if (e.Change == VeinChange.OreTaken && !e.EquipmentId.IsValid)
            {
                Credit(e.VeinId, e.AmountKilograms);
            }
        }
    }
}
