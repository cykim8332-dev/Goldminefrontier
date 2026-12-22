using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 098: combat data and sides (developer decisions) — the guard is stronger (health 100, attack 10 every second), the thief
    /// weaker but faster (health 60, attack 6 every 1.2 s, 3.0 m/s vs 2.5), both fight up close (1.5 m); at 0 health a character is
    /// down: the guard gets up after 1 game hour with half health, the thief is caught. The roster gives Guard#n / Thief#n ids.
    /// (전투 데이터와 진영: 카드 값, 검사, 진영 판별, 명단, 체력 범위, 상태)
    /// </summary>
    public class CombatDataTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Combat/";

        private CombatantDefinition _guard;
        private CombatantDefinition _thief;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _guard = AssetDatabase.LoadAssetAtPath<CombatantDefinition>(Folder + "Combatant_Guard.asset");
            _thief = AssetDatabase.LoadAssetAtPath<CombatantDefinition>(Folder + "Combatant_Thief.asset");
            Assert.IsNotNull(_guard, "guard card");
            Assert.IsNotNull(_thief, "thief card");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private CombatantDefinition MakeCard(string id, System.Action<SerializedObject> edit = null)
        {
            var card = ScriptableObject.CreateInstance<CombatantDefinition>();
            card.name = id;
            _made.Add(card);
            var s = new SerializedObject(card);
            s.FindProperty("_definitionId").stringValue = id;
            s.FindProperty("_displayName").stringValue = id;
            edit?.Invoke(s);
            s.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static CombatRoster NewRoster(IdGenerator ids = null)
        {
            IdGenerator gen = ids ?? new IdGenerator();
            return new CombatRoster(gen.Next);
        }

        [Test]
        public void Cards_HaveTheDevelopersValues()
        {
            Assert.IsEmpty(_guard.Validate());
            Assert.IsEmpty(_thief.Validate());

            Assert.AreEqual("combatant.guard", _guard.DefinitionId);
            Assert.AreEqual(CombatFaction.Ally, _guard.Faction);
            Assert.AreEqual(100, _guard.MaxHealth);
            Assert.AreEqual(10, _guard.AttackDamage);
            Assert.AreEqual(12f, _guard.AttackRange, 1e-4f, "STEP 117: shoots a rifle from 12 m");
            Assert.AreEqual(1f, _guard.AttackIntervalSeconds, 1e-4f);
            Assert.AreEqual(2.5f, _guard.MoveSpeed, 1e-4f, "same as the miners");
            Assert.IsTrue(_guard.RecoversWhenDown);
            Assert.AreEqual(60, _guard.RecoveryGameMinutes, "gets up after 1 game hour");
            Assert.AreEqual(50, _guard.RecoveredHealth, "with half health");

            Assert.AreEqual("combatant.thief", _thief.DefinitionId);
            Assert.AreEqual(CombatFaction.Enemy, _thief.Faction);
            Assert.AreEqual(60, _thief.MaxHealth);
            Assert.AreEqual(6, _thief.AttackDamage);
            Assert.AreEqual(8f, _thief.AttackRange, 1e-4f, "STEP 117: shoots a pistol from 8 m, the guard reaches further");
            Assert.AreEqual(1.2f, _thief.AttackIntervalSeconds, 1e-4f);
            Assert.AreEqual(3f, _thief.MoveSpeed, 1e-4f, "faster, so it can run away");
            Assert.IsFalse(_thief.RecoversWhenDown, "a thief is caught");
            Assert.AreEqual(0, _thief.RecoveredHealth);

            // The guard wins one on one: it needs fewer hits and hits more often.
            int guardHitsNeeded = (_thief.MaxHealth + _guard.AttackDamage - 1) / _guard.AttackDamage;
            int thiefHitsNeeded = (_guard.MaxHealth + _thief.AttackDamage - 1) / _thief.AttackDamage;
            Assert.Less(guardHitsNeeded * _guard.AttackIntervalSeconds, thiefHitsNeeded * _thief.AttackIntervalSeconds);
        }

        [Test]
        public void Checks_RefuseBadValues()
        {
            Assert.IsEmpty(MakeCard("combatant.ok").Validate(), "the defaults are a valid guard");
            Assert.IsNotEmpty(MakeCard("combatant.no_side", s => s.FindProperty("_faction").enumValueIndex = 0).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.no_health", s => s.FindProperty("_maxHealth").intValue = 0).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.no_attack", s => s.FindProperty("_attackDamage").intValue = 0).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.no_reach", s => s.FindProperty("_attackRange").floatValue = 0f).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.far", s => s.FindProperty("_attackRange").floatValue = 50f).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.no_wait", s => s.FindProperty("_attackIntervalSeconds").floatValue = 0f).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.still", s => s.FindProperty("_moveSpeed").floatValue = 0f).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.never_up", s => s.FindProperty("_recoveryGameMinutes").intValue = 0).Validate());
            Assert.IsNotEmpty(MakeCard("combatant.up_empty", s => s.FindProperty("_recoveredHealthPercent").intValue = 0).Validate());
            Assert.IsEmpty(MakeCard("combatant.caught", s =>
            {
                s.FindProperty("_faction").enumValueIndex = (int)CombatFaction.Enemy;
                s.FindProperty("_recoversWhenDown").boolValue = false;
                s.FindProperty("_recoveryGameMinutes").intValue = 0;
                s.FindProperty("_recoveredHealthPercent").intValue = 0;
            }).Validate(), "recovery values are not needed when it does not recover");
        }

        [Test]
        public void Sides_OnlyDifferentRealSidesAreEnemies()
        {
            Assert.IsTrue(CombatSides.AreEnemies(CombatFaction.Ally, CombatFaction.Enemy));
            Assert.IsTrue(CombatSides.AreEnemies(CombatFaction.Enemy, CombatFaction.Ally));
            Assert.IsFalse(CombatSides.AreEnemies(CombatFaction.Ally, CombatFaction.Ally));
            Assert.IsFalse(CombatSides.AreEnemies(CombatFaction.Enemy, CombatFaction.Enemy));
            Assert.IsFalse(CombatSides.AreEnemies(CombatFaction.None, CombatFaction.Enemy));
            Assert.AreEqual(EntityKind.Guard, CombatSides.KindOf(CombatFaction.Ally));
            Assert.AreEqual(EntityKind.Thief, CombatSides.KindOf(CombatFaction.Enemy));
            Assert.AreEqual(EntityKind.None, CombatSides.KindOf(CombatFaction.None));

            CombatRoster roster = NewRoster();
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit g1));
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit g2));
            Assert.IsTrue(roster.TryAdd(_thief, out CombatUnit t1));
            Assert.IsTrue(g1.IsEnemyOf(t1));
            Assert.IsTrue(t1.IsEnemyOf(g1));
            Assert.IsFalse(g1.IsEnemyOf(g2), "guards do not fight each other");
            Assert.IsFalse(g1.IsEnemyOf(g1));
            Assert.IsFalse(g1.IsEnemyOf(null));
        }

        [Test]
        public void Roster_GivesNewIdsOfTheRightKind_AtFullHealthAndIdle()
        {
            var ids = new IdGenerator();
            CombatRoster roster = NewRoster(ids);
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit g1));
            Assert.IsTrue(roster.TryAdd(_thief, out CombatUnit t1));
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit g2));

            Assert.AreEqual(new GameId(EntityKind.Guard, 1), g1.Id);
            Assert.AreEqual(new GameId(EntityKind.Guard, 2), g2.Id);
            Assert.AreEqual(new GameId(EntityKind.Thief, 1), t1.Id);
            Assert.AreEqual(100, g1.Health);
            Assert.AreEqual(60, t1.Health);
            Assert.AreEqual(CombatState.Idle, g1.State);
            Assert.AreSame(_guard, g1.Card);
            Assert.AreEqual(3, roster.Count);
            CollectionAssert.AreEqual(new[] { g1, t1, g2 }, roster.All);
            CollectionAssert.AreEqual(new[] { g1, g2 }, roster.OfFaction(CombatFaction.Ally));
            CollectionAssert.AreEqual(new[] { t1 }, roster.OfFaction(CombatFaction.Enemy));
            Assert.IsTrue(roster.TryGet(t1.Id, out CombatUnit found));
            Assert.AreSame(t1, found);
        }

        [Test]
        public void Roster_RefusesBadCardsAndBadIds_AndRemoves()
        {
            CombatRoster roster = NewRoster();
            Assert.IsFalse(roster.TryAdd(null, out CombatUnit none));
            Assert.IsNull(none);
            Assert.IsFalse(roster.TryAdd(MakeCard("combatant.bad", s => s.FindProperty("_maxHealth").intValue = 0), out _));
            Assert.AreEqual(0, roster.Count);

            // An id generator that repeats itself or gives the wrong kind is refused — no two characters share an id.
            var same = new CombatRoster(kind => new GameId(kind, 7));
            Assert.IsTrue(same.TryAdd(_guard, out _));
            Assert.IsFalse(same.TryAdd(_guard, out _), "the same id twice");
            Assert.AreEqual(1, same.Count);
            var wrong = new CombatRoster(kind => new GameId(EntityKind.Worker, 1));
            Assert.IsFalse(wrong.TryAdd(_guard, out _), "a worker id is not a guard id");

            Assert.IsTrue(roster.TryAdd(_thief, out CombatUnit thief));
            Assert.IsTrue(roster.Remove(thief.Id));
            Assert.IsFalse(roster.Remove(thief.Id), "already gone");
            Assert.IsFalse(roster.Contains(thief.Id));
            Assert.AreEqual(0, roster.Count);
        }

        [Test]
        public void Health_StaysBetweenZeroAndFull_AndZeroIsDown()
        {
            CombatRoster roster = NewRoster();
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit guard));
            Assert.AreEqual(100, guard.SetHealth(250), "not above full");
            Assert.AreEqual(40, guard.SetHealth(40));
            Assert.IsFalse(guard.IsDown);
            Assert.AreEqual(0, guard.SetHealth(-30), "not below 0");
            Assert.IsTrue(guard.IsDown, "0 health is down");
            Assert.AreEqual(CombatState.Down, guard.State);

            Assert.IsFalse(guard.TrySetState(CombatState.Attacking), "cannot fight without health");
            Assert.IsFalse(guard.TrySetState(CombatState.Idle));
            Assert.AreEqual(CombatState.Down, guard.State);

            // Getting up (STEP 099+): health first, then a new state.
            guard.SetHealth(_guard.RecoveredHealth);
            Assert.IsTrue(guard.IsDown, "health alone does not stand it up");
            Assert.IsTrue(guard.TrySetState(CombatState.Idle));
            Assert.AreEqual(50, guard.Health);
            Assert.IsFalse(guard.IsDown);
        }

        [Test]
        public void States_ChangeFreelyWithHealth()
        {
            CombatRoster roster = NewRoster();
            Assert.IsTrue(roster.TryAdd(_thief, out CombatUnit thief));
            foreach (CombatState state in new[] { CombatState.Moving, CombatState.Attacking, CombatState.Retreating, CombatState.Idle })
            {
                Assert.IsTrue(thief.TrySetState(state), state.ToString());
                Assert.AreEqual(state, thief.State);
            }
            Assert.IsFalse(thief.TrySetState((CombatState)99), "unknown state");
            Assert.IsTrue(thief.TrySetState(CombatState.Down), "can be put down directly");
            Assert.IsTrue(thief.IsDown);
        }

        [Test]
        public void NewGame_EmptiesTheRoster()
        {
            CombatRoster roster = NewRoster();
            Assert.IsTrue(roster.TryAdd(_guard, out CombatUnit guard));
            Assert.IsTrue(roster.TryAdd(_thief, out _));
            roster.ResetToNewGame();
            Assert.AreEqual(0, roster.Count);
            Assert.IsFalse(roster.Contains(guard.Id));
            Assert.IsEmpty(roster.OfFaction(CombatFaction.Ally));
        }

        [Test]
        public void SystemCardCheck_NeedsAValidCardOnTheRightSide()
        {
            Assert.IsEmpty(CombatSystem.CheckCard(_guard, CombatFaction.Ally, "Guard"));
            Assert.IsEmpty(CombatSystem.CheckCard(_thief, CombatFaction.Enemy, "Thief"));
            Assert.IsNotEmpty(CombatSystem.CheckCard(null, CombatFaction.Ally, "Guard"));
            Assert.IsNotEmpty(CombatSystem.CheckCard(_thief, CombatFaction.Ally, "Guard"), "a thief card in the guard slot");
            Assert.IsNotEmpty(CombatSystem.CheckCard(MakeCard("combatant.bad", s => s.FindProperty("_attackDamage").intValue = 0),
                CombatFaction.Ally, "Guard"));
        }
    }
}
