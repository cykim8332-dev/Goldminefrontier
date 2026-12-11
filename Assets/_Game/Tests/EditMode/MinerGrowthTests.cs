using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 067: experience and growth (developer decisions) — ore taken from a vein is shared among its Mining miners by their
    /// rates (shares add up exactly) and goes on each miner's mined record; 100 XP per tonne; next to a skill-70+ mentor an
    /// apprentice below skill 50 earns 2× XP; +1 skill per 1,000 XP, at most +20 above the hiring skill and never above 100;
    /// the salary stays; the roster saves the hiring skill and the mined record (version 2) and still reads version 1.
    /// (경험치·성장: 비율대로 나눈 개인 생산 기록, 1t당 100 XP, 베테랑 옆 신입 2배, 1,000 XP마다 숙련도 +1(최대 +20), 급여 그대로, 저장)
    /// </summary>
    public class MinerGrowthTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string WorkerFolder = "Assets/_Game/Data/Configs/Workers/";

        private OreVeinDefinition _cardA;
        private WorkerTypeDefinition _type;
        private GrowthRules _rules;
        private EventBus _bus;
        private OreVeins _veins;
        private WorkerRoster _roster;
        private HashSet<GameId> _unpaid;
        private MinerActivities _activities;
        private MinerJobs _jobs;
        private MinerGrowth _growth;
        private Dictionary<GameId, long> _rate;
        private GameId _a;
        private long _next;
        private int _hired;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(WorkerFolder + "WorkerType_Rookie.asset");
            var card = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(WorkerFolder + "WorkerRules_Default.asset");
            Assert.IsTrue(GrowthRules.TryFrom(card, out _rules), "growth values on the worker rules card");
            _next = 0;
            _hired = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA) }, () => new GameId(EntityKind.OreVein, ++_next),
                k => k == _cardA.DefinitionId ? _cardA : null);
            _a = _veins.VeinIds[0];
            _roster = new WorkerRoster(_bus, () => new GameId(EntityKind.Worker, ++_next), k => k == _type.DefinitionId ? _type : null);
            _unpaid = new HashSet<GameId>();
            _activities = new MinerActivities(_roster, _unpaid.Contains, _bus);
            _jobs = new MinerJobs(_veins, _roster, _activities, _unpaid.Contains, _bus);
            _rate = new Dictionary<GameId, long>();
            _growth = new MinerGrowth(_roster, _veins, _activities, (vein, id) => _rate.TryGetValue(id, out long r) ? r : 1000, _rules, null);
        }

        [TearDown]
        public void TearDown()
        {
            _growth.Dispose();
            _jobs.Dispose();
            _activities.Dispose();
        }

        private GameId Hire(int skill, long salary = 100)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, "Miner " + (char)('A' + _hired++), new WorkerStats(50, 50, skill, 50), salary, out GameId id));
            return id;
        }

        private GameId HireMining(int skill, long rate = 1000)
        {
            GameId id = Hire(skill);
            _rate[id] = rate;
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(id, _a));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(id, MinerActivity.Mining));
            return id;
        }

        private WorkerState Worker(GameId id)
        {
            Assert.IsTrue(_roster.TryGet(id, out WorkerState worker));
            return worker;
        }

        [Test]
        public void Card_HasTheDevelopersGrowthRules()
        {
            Assert.AreEqual(100, _rules.ExperiencePerTon, "developer decision: 100 XP per tonne");
            Assert.AreEqual(1000, _rules.ExperiencePerSkillPoint, "+1 skill per 1,000 XP");
            Assert.AreEqual(20, _rules.MaxSkillGrowth, "at most +20 above the hiring skill");
            Assert.AreEqual(70, _rules.MentorSkill);
            Assert.AreEqual(50, _rules.ApprenticeBelowSkill);
            Assert.AreEqual(200, _rules.ApprenticeExperiencePercent, "apprentices next to a mentor: 2x");

            Assert.AreEqual(30, _rules.SkillFor(30, 999));
            Assert.AreEqual(31, _rules.SkillFor(30, 1000));
            Assert.AreEqual(50, _rules.SkillFor(30, 20_000));
            Assert.AreEqual(50, _rules.SkillFor(30, 900_000), "never more than +20");
            Assert.AreEqual(100, _rules.SkillFor(95, 20_000), "never above 100");
            Assert.AreEqual(-1, _rules.SkillFor(30, -1));
            Assert.AreEqual(-1, default(GrowthRules).SkillFor(30, 1000));
            Assert.IsTrue(_rules.IsMentor(70));
            Assert.IsFalse(_rules.IsMentor(69));
            Assert.IsTrue(_rules.IsApprentice(49));
            Assert.IsFalse(_rules.IsApprentice(50));
            Assert.Throws<System.ArgumentException>(() => new GrowthRules(0, 1000, 20, 70, 50, 200));
            Assert.Throws<System.ArgumentException>(() => new GrowthRules(100, 1000, 20, 70, 50, 99));
        }

        [Test]
        public void OreTaken_IsSharedByRate_AndAddsUpExactly()
        {
            GameId fast = HireMining(60, 1400);
            GameId slow = HireMining(60, 700);
            GameId resting = HireMining(60, 1000);
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(resting, MinerActivity.Resting));

            Assert.AreEqual(1000, _growth.Credit(_a, 1000));
            Assert.AreEqual(667, Worker(fast).MinedKilograms, "2/3 of the ore (largest remainder gets the odd kilogram)");
            Assert.AreEqual(333, Worker(slow).MinedKilograms);
            Assert.AreEqual(0, Worker(resting).MinedKilograms, "only miners Mining share the ore");

            var random = new System.Random(67);
            for (int i = 0; i < 500; i++)
            {
                _rate[fast] = random.Next(1, 1501);
                _rate[slow] = random.Next(1, 1501);
                _growth.Credit(_a, random.Next(1, 50));
            }
            Assert.AreEqual(Vein(_a).ProducedKilograms, 0, "Credit alone takes no ore");
            long credited = Worker(fast).MinedKilograms + Worker(slow).MinedKilograms;
            Assert.Greater(credited, 1000);

            // Through the vein: the ore taken equals the records gained.
            long before = credited;
            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_a, 1234, out long taken));
            Assert.AreEqual(1234, taken);
            Assert.AreEqual(0, Worker(fast).MinedKilograms + Worker(slow).MinedKilograms - before, "the growth here is not subscribed (no bus)");
            var excavator = new GameId(EntityKind.Equipment, 777);
            Assert.AreEqual(VeinResult.Success, _veins.TryAddEquipment(_a, excavator));
            using (var listening = new MinerGrowth(_roster, _veins, _activities, (v, id) => 1000, _rules, _bus))
            {
                Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_a, 1234, out taken));
                // STEP 071: ore dug by the vein's excavator is not the miners' work.
                Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_a, 500, new GameId(EntityKind.OreBatch, 9001), excavator, out _));
            }
            Assert.AreEqual(before + 1234, Worker(fast).MinedKilograms + Worker(slow).MinedKilograms, "vein ore taken by miners = records gained");
            Assert.AreEqual(0, _growth.Credit(_a, 0));
            Assert.AreEqual(0, _growth.Credit(new GameId(EntityKind.OreVein, 999), 10));
        }

        private OreVeinState Vein(GameId id)
        {
            Assert.IsTrue(_veins.TryGet(id, out OreVeinState vein));
            return vein;
        }

        [Test]
        public void Experience_100PerTon_ApprenticeEarnsDoubleOnlyNextToAMiningMentor()
        {
            GameId apprentice = HireMining(30);
            _growth.Credit(_a, 2500);
            Assert.AreEqual(250, Worker(apprentice).Experience, "2.5 t alone = 250 XP");

            GameId mentor = HireMining(80);
            _growth.Credit(_a, 2000); // 1 t each
            Assert.AreEqual(250 + 200, Worker(apprentice).Experience, "1 t next to a mentor = 200 XP");
            Assert.AreEqual(100, Worker(mentor).Experience, "the mentor earns normally");

            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(mentor, MinerActivity.Resting));
            _growth.Credit(_a, 1000);
            Assert.AreEqual(450 + 100, Worker(apprentice).Experience, "a resting mentor does not teach");

            // Parts below one XP are kept: 3 kg ten times = 30 kg = 3 XP.
            long xp = Worker(apprentice).Experience;
            for (int i = 0; i < 10; i++)
            {
                _growth.Credit(_a, 3);
            }
            Assert.AreEqual(xp + 3, Worker(apprentice).Experience);
            Assert.AreEqual(2500 + 1000 + 1000 + 30, Worker(apprentice).MinedKilograms);
        }

        [Test]
        public void Skill_GrowsWithExperience_UpTo20MoreAndNever100Plus_SalaryStays()
        {
            GameId rookie = HireMining(40);
            var grown = new List<WorkerChangedEvent>();
            _bus.Subscribe<WorkerChangedEvent>(e => { if (e.Change == WorkerChange.SkillGrown) grown.Add(e); });

            _growth.Credit(_a, 9_999); // 999 XP
            Assert.AreEqual(40, Worker(rookie).Stats.Skill);
            _growth.Credit(_a, 1); // 1,000 XP
            Assert.AreEqual(41, Worker(rookie).Stats.Skill, "+1 at 1,000 XP");
            Assert.AreEqual(1, grown.Count);
            _growth.Credit(_a, 500_000); // +50,000 XP
            Assert.AreEqual(60, Worker(rookie).Stats.Skill, "at most +20 above the hiring skill");
            Assert.AreEqual(40, Worker(rookie).StartSkill);
            Assert.AreEqual(100, Worker(rookie).DailySalary, "developer decision: the salary stays as hired");
            Assert.AreEqual(50, Worker(rookie).Stats.Strength, "other stats stay");

            GameId veteran = Hire(95);
            _rate[veteran] = 1000;
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddExperience(veteran, 30_000));
            Assert.AreEqual(WorkerResult.Success, _roster.TryGrowSkill(veteran, 20));
            Assert.AreEqual(100, Worker(veteran).Stats.Skill, "never above 100");
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TryGrowSkill(veteran, 0));
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TryAddMined(veteran, 0));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryGrowSkill(new GameId(EntityKind.Worker, 999), 1));
        }

        [Test]
        public void SaveVersion2_KeepsHiringSkillAndRecord_Version1StillLoads()
        {
            GameId id = HireMining(40);
            _growth.Credit(_a, 23_456);
            WorkerState w = Worker(id);
            Assert.AreEqual(42, w.Stats.Skill);
            string json = _roster.CaptureJson();

            var loaded = new WorkerRoster(new EventBus(), () => new GameId(EntityKind.Worker, ++_next), k => k == _type.DefinitionId ? _type : null);
            Assert.AreEqual(2, loaded.SaveDataVersion);
            Assert.IsTrue(loaded.TryValidateJson(json, 2, out string error), error);
            loaded.RestoreJson(json, 2);
            Assert.IsTrue(loaded.TryGet(id, out WorkerState back));
            Assert.AreEqual(42, back.Stats.Skill);
            Assert.AreEqual(40, back.StartSkill, "the hiring skill is kept, so the +20 limit survives loading");
            Assert.AreEqual(23_456, back.MinedKilograms);
            Assert.AreEqual(w.Experience, back.Experience);
            Assert.AreEqual(json, loaded.CaptureJson());

            // An older save (version 1) has no hiring skill or record: today's skill is the hiring skill, nothing mined yet.
            loaded.RestoreJson(json, 1);
            Assert.IsTrue(loaded.TryGet(id, out back));
            Assert.AreEqual(42, back.StartSkill);
            Assert.AreEqual(0, back.MinedKilograms);

            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"startSkill\":40", "\"startSkill\":43"), 2, out _), "hiring skill above today's");
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"minedKilograms\":23456", "\"minedKilograms\":-1"), 2, out _));
        }
    }
}
