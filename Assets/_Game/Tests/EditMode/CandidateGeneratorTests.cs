using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 055: hiring candidates — the same seed always makes the same candidates; every candidate is valid with stats inside
    /// its type's range, salary from the STEP 053 rules, the type's hire cost and a name from the English lists; types appear
    /// as often as decided (rookie 35, strong 20, enduring 20, technician 15, veteran 10); bad setups are refused.
    /// (채용 후보 생성: 같은 시드 = 같은 후보, 유형 범위 안 능력치, 급여 규칙, 이름 목록, 유형 빈도, 잘못된 설정 거부)
    /// </summary>
    public class CandidateGeneratorTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private static readonly string[] TypeFiles = { "Rookie", "Strong", "Enduring", "Technician", "Veteran" };

        private WorkerRules _rules;
        private List<WorkerTypeDefinition> _types;
        private WorkerNamesDefinition _names;
        private CandidateGenerator _generator;
        private long _nextId;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            Assert.IsTrue(WorkerRules.TryFrom(AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset"), out _rules));
            _types = TypeFiles.Select(f => AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_" + f + ".asset")).ToList();
            _names = AssetDatabase.LoadAssetAtPath<WorkerNamesDefinition>(Folder + "WorkerNames_English.asset");
            Assert.IsNotNull(_names);
            _generator = new CandidateGenerator(_rules, _types, _names);
            _nextId = 0;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private GameId NextId() => new GameId(EntityKind.Candidate, ++_nextId);

        private List<WorkerCandidate> Make(ulong seed, int count)
        {
            var random = new GameRandom(seed);
            var list = new List<WorkerCandidate>();
            for (int i = 0; i < count; i++)
            {
                list.Add(_generator.Generate(random, NextId()));
            }
            return list;
        }

        private static string Describe(WorkerCandidate c) => c.Name + "|" + c.Type.DefinitionId + "|" + c.Stats + "|" + c.DailySalary + "|" + c.HireCost;

        [Test]
        public void Cards_HoldTheDevelopersDecisions()
        {
            CollectionAssert.AreEqual(new[] { 35, 20, 20, 15, 10 }, _types.Select(t => t.CandidateWeight), "rookie 35, strong 20, enduring 20, technician 15, veteran 10");
            Assert.AreEqual(100, _generator.TotalWeight);
            Assert.IsEmpty(_names.Validate());
            Assert.AreEqual(30, _names.FirstNames.Count);
            Assert.AreEqual(30, _names.LastNames.Count);
            Assert.AreEqual(900, _names.CombinationCount, "900 different names");
        }

        [Test]
        public void SameSeed_MakesTheSameCandidates()
        {
            List<string> first = Make(2055, 200).Select(Describe).ToList();
            List<string> again = Make(2055, 200).Select(Describe).ToList();
            CollectionAssert.AreEqual(first, again, "fixed seed: the same 200 candidates");
            List<string> other = Make(2056, 200).Select(Describe).ToList();
            Assert.AreNotEqual(first, other, "another seed: other candidates");
        }

        [Test]
        public void FirstCandidates_ForAFixedSeed_NeverChange()
        {
            // Regression guard: if the rules, cards or random numbers change, these change too (update them on purpose only; last in STEP 132: new daily pay $120 + $2 per average stat point).
            CollectionAssert.AreEqual(new[]
            {
                "June Hale|worker.rookie|STR 39 / END 26 / SKL 20 / TEC 17|171|100",
                "Eli Miller|worker.veteran|STR 59 / END 70 / SKL 86 / TEC 50|252|600",
                "Otis Young|worker.strong|STR 87 / END 57 / SKL 37 / TEC 18|219|300",
            }, Make(55, 3).Select(Describe).ToList());
        }

        [Test]
        public void EveryCandidate_IsValid_AndFollowsItsType()
        {
            var firstNames = new HashSet<string>(_names.FirstNames);
            var lastNames = new HashSet<string>(_names.LastNames);
            var ids = new HashSet<GameId>();
            foreach (WorkerCandidate c in Make(9, 5_000))
            {
                Assert.IsTrue(c.IsValid, c.ToString());
                Assert.IsTrue(ids.Add(c.Id), "every candidate has its own id");
                WorkerTypeDefinition t = c.Type;
                Assert.That(c.Stats.Strength, Is.InRange(t.Strength.Min, t.Strength.Max), c.ToString());
                Assert.That(c.Stats.Endurance, Is.InRange(t.Endurance.Min, t.Endurance.Max), c.ToString());
                Assert.That(c.Stats.Skill, Is.InRange(t.Skill.Min, t.Skill.Max), c.ToString());
                Assert.That(c.Stats.Technique, Is.InRange(t.Technique.Min, t.Technique.Max), c.ToString());
                Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, c.Stats, out long salary));
                Assert.AreEqual(salary, c.DailySalary, "salary from the stats (STEP 053)");
                Assert.AreEqual(t.HireCost, c.HireCost, "hire cost from the type");
                string[] parts = c.Name.Split(' ');
                Assert.AreEqual(2, parts.Length, c.Name);
                Assert.IsTrue(firstNames.Contains(parts[0]) && lastNames.Contains(parts[1]), c.Name);
                Assert.LessOrEqual(c.Name.Length, WorkerRoster.MaxNameLength);
            }
        }

        [Test]
        public void StatsCoverTheWholeRange_OfEachType()
        {
            var seenMin = new HashSet<string>();
            var seenMax = new HashSet<string>();
            foreach (WorkerCandidate c in Make(10, 20_000))
            {
                if (c.Stats.Strength == c.Type.Strength.Min) seenMin.Add(c.Type.DefinitionId);
                if (c.Stats.Strength == c.Type.Strength.Max) seenMax.Add(c.Type.DefinitionId);
            }
            Assert.AreEqual(5, seenMin.Count, "every type's lowest strength appears");
            Assert.AreEqual(5, seenMax.Count, "every type's highest strength appears");
        }

        [Test]
        public void TypesAppear_AsOftenAsDecided()
        {
            Dictionary<string, int> counts = Make(11, 20_000).GroupBy(c => c.Type.DefinitionId).ToDictionary(g => g.Key, g => g.Count());
            Assert.That(counts["worker.rookie"], Is.InRange(6_700, 7_300), "rookie about 35%");
            Assert.That(counts["worker.strong"], Is.InRange(3_700, 4_300), "strong about 20%");
            Assert.That(counts["worker.enduring"], Is.InRange(3_700, 4_300), "enduring about 20%");
            Assert.That(counts["worker.technician"], Is.InRange(2_700, 3_300), "technician about 15%");
            Assert.That(counts["worker.veteran"], Is.InRange(1_700, 2_300), "veteran about 10%");
        }

        [Test]
        public void Technicians_HaveWomensNames_AndAQuarterOfTheOthers()
        {
            List<WorkerCandidate> all = Make(13, 20_000);
            Assert.IsTrue(all.Where(c => c.Type.WomenOnly).All(c => _names.IsWomansName(c.Name) == true), "technicians are women");
            List<WorkerCandidate> others = all.Where(c => !c.Type.WomenOnly).ToList();
            Assert.That(others.Count(c => _names.IsWomansName(c.Name) == true) / (double)others.Count, Is.InRange(0.23, 0.27));
        }

        [Test]
        public void ATypeWithWeightZero_NeverAppears()
        {
            var never = Object.Instantiate(_types[4]); // veteran copy
            _created.Add(never);
            var so = new SerializedObject(never);
            so.FindProperty("_definitionId").stringValue = "worker.never";
            so.FindProperty("_candidateWeight").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            var generator = new CandidateGenerator(_rules, new[] { _types[0], never }, _names);
            var random = new GameRandom(12);
            for (int i = 0; i < 2_000; i++)
            {
                Assert.AreSame(_types[0], generator.Generate(random, NextId()).Type);
            }
        }

        [Test]
        public void BadSetups_AndBadIds_AreRefused()
        {
            Assert.Throws<ArgumentException>(() => new CandidateGenerator(default, _types, _names), "no rules");
            Assert.Throws<ArgumentException>(() => new CandidateGenerator(_rules, _types, null), "no names");
            Assert.Throws<ArgumentException>(() => new CandidateGenerator(_rules, new List<WorkerTypeDefinition>(), _names), "no types");
            Assert.Throws<ArgumentException>(() => new CandidateGenerator(_rules, new WorkerTypeDefinition[] { null }, _names), "empty type");
            Assert.Throws<ArgumentNullException>(() => new CandidateGenerator(_rules, null, _names));

            var badNames = ScriptableObject.CreateInstance<WorkerNamesDefinition>();
            _created.Add(badNames);
            var so = new SerializedObject(badNames);
            so.FindProperty("_definitionId").stringValue = "worker.bad_names";
            so.FindProperty("_displayName").stringValue = "Bad";
            so.FindProperty("_firstNames").arraySize = 2;
            so.FindProperty("_firstNames").GetArrayElementAtIndex(0).stringValue = "Jo Ann";
            so.FindProperty("_firstNames").GetArrayElementAtIndex(1).stringValue = "Maximiliano1";
            so.FindProperty("_lastNames").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            List<string> errors = badNames.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains("no spaces")), string.Join(" | ", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("1 to 11")), string.Join(" | ", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Last name list is empty")), string.Join(" | ", errors));
            Assert.Throws<ArgumentException>(() => new CandidateGenerator(_rules, _types, badNames));

            var random = new GameRandom(1);
            Assert.Throws<ArgumentException>(() => _generator.Generate(random, new GameId(EntityKind.Worker, 1)), "needs a Candidate id");
            Assert.Throws<ArgumentException>(() => _generator.Generate(random, GameId.None));
            Assert.Throws<ArgumentNullException>(() => _generator.Generate(null, NextId()));
        }
    }
}
