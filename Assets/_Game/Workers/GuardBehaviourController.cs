using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Makes the guard bodies follow the guards' decisions (STEP 101). Every frame: tells <see cref="GuardTactics"/> how each walk
    /// went (arrived / failed), collects what every guard knows and where the standing thieves are (combat position list), asks
    /// for the orders and carries them out — walk with the guard's <see cref="CharacterMover"/> (a new walk only when the
    /// destination moved), stand still, attack through <see cref="CombatResolver"/> (it decides reach, interval and damage), or
    /// lie down. Every game minute a guard resting at the post gets health back through the combat system.
    /// Put it next to the <see cref="GuardSpawner"/>.
    /// (경비원 판단을 실제 몸 동작으로: 걷기·멈춤·공격·눕기, 초소에서 쉬는 경비원 체력 회복)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardBehaviourController : MonoBehaviour
    {
        /// <summary>A walk is sent again only when its destination moved farther than this, metres.</summary>
        public const float RepathDistance = 0.5f;

        private sealed class Applied
        {
            public GuardOrderKind Kind = (GuardOrderKind)(-1);
            public Vector3 Point;
            public bool Walking;
        }

        [Tooltip("Puts the guard bodies in the mine (and knows the zone).")]
        [SerializeField] private GuardSpawner _spawner;

        private readonly List<GuardSense> _senses = new List<GuardSense>();
        private readonly List<GuardView> _bodies = new List<GuardView>();
        private readonly List<ThreatSense> _threats = new List<ThreatSense>();
        private readonly List<GuardOrder> _orders = new List<GuardOrder>();
        private readonly Dictionary<GameId, Applied> _applied = new Dictionary<GameId, Applied>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private EventBus _events;
        private long _attackKey;

        public GuardSpawner Spawner => _spawner;

        /// <summary>Attacks guards landed so far (for tests).</summary>
        public int AttacksLanded { get; private set; }

        private void Awake()
        {
            if (_spawner == null)
            {
                _spawner = GetComponent<GuardSpawner>();
            }
        }

        private void Start()
        {
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameMinutePassedEvent>(OnMinute);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            _events = null;
        }

        private void Update()
        {
            GuardSystem guards = GuardSystem.Current;
            CombatSystem combat = CombatSystem.Current;
            if (_spawner == null || guards == null || guards.Tactics == null || combat == null || combat.Resolver == null)
            {
                return;
            }
            GuardTactics tactics = guards.Tactics;
            long minute = CurrentMinute();
            double now = combat.Resolver.Now;
            tactics.SetZone(_spawner.ZoneCenter, _spawner.ZoneRadius);
            if (tactics.SpotFilter == null)
            {
                tactics.SpotFilter = IsReachableSpot;
            }
            ReportWalks(tactics, minute, now);
            Collect(guards, combat);
            tactics.Think(now, minute, _senses, _threats, _orders);
            for (int i = 0; i < _orders.Count; i++)
            {
                Apply(_orders[i], _bodies[i], combat, tactics, now);
            }
            DropMissing();
        }

        // Arrived or failed walks of the last frames, before the next decision.
        private void ReportWalks(GuardTactics tactics, long minute, double now)
        {
            foreach (KeyValuePair<GameId, Applied> pair in _applied)
            {
                Applied a = pair.Value;
                if (!a.Walking || !_spawner.TryGetGuard(pair.Key, out GuardView view) || view.Mover == null)
                {
                    continue;
                }
                if (view.Mover.State == MoveState.Arrived)
                {
                    a.Walking = false;
                    tactics.ReportArrived(pair.Key, minute);
                }
                else if (view.Mover.State == MoveState.Failed)
                {
                    a.Walking = false;
                    a.Kind = (GuardOrderKind)(-1);
                    tactics.ReportMoveFailed(pair.Key, now);
                }
            }
        }

        private void Collect(GuardSystem guards, CombatSystem combat)
        {
            _senses.Clear();
            _bodies.Clear();
            _threats.Clear();
            for (int nRecord = 0; nRecord < guards.Hiring.Guards.Count; nRecord++)
            {
                GuardRecord record = guards.Hiring.Guards[nRecord];
                if (!_spawner.TryGetGuard(record.Id, out GuardView view) || !combat.Roster.TryGet(record.Id, out CombatUnit unit))
                {
                    continue;
                }
                _senses.Add(new GuardSense
                {
                    Id = record.Id,
                    Position = view.transform.position,
                    Home = _spawner.PlacePosition(record.Place),
                    Health = unit.Health,
                    AttackRange = unit.Card.AttackRange,
                    IsDown = unit.IsDown,
                    IsUnpaid = guards.Payroll != null && guards.Payroll.IsUnpaid(record.Id),
                    LastHitBy = unit.LastHitBy,
                    LastHitTime = unit.LastHitTime,
                });
                _bodies.Add(view);
            }
            for (int nUnit = 0; nUnit < combat.Roster.All.Count; nUnit++)
            {
                CombatUnit unit = combat.Roster.All[nUnit];
                if (unit.Faction == CombatFaction.Enemy && !unit.IsDown && combat.Positions.TryGet(unit.Id, out Vector3 position))
                {
                    _threats.Add(new ThreatSense(unit.Id, position));
                }
            }
        }

        private void Apply(GuardOrder order, GuardView view, CombatSystem combat, GuardTactics tactics, double now)
        {
            if (!_applied.TryGetValue(order.GuardId, out Applied a))
            {
                a = new Applied();
                _applied.Add(order.GuardId, a);
            }
            CharacterMover mover = view.Mover;
            view.SetLyingDown(order.Kind == GuardOrderKind.LieDown);
            switch (order.Kind)
            {
                case GuardOrderKind.MoveTo:
                    bool same = a.Kind == GuardOrderKind.MoveTo && Flat(a.Point, order.Point) <= RepathDistance;
                    if (!same && mover != null)
                    {
                        a.Kind = GuardOrderKind.MoveTo;
                        a.Point = order.Point;
                        a.Walking = true;
                        if (mover.MoveTo(order.Point) != MoveFailure.None)
                        {
                            a.Walking = false;
                            a.Kind = (GuardOrderKind)(-1);
                            tactics.ReportMoveFailed(order.GuardId, now);
                        }
                    }
                    break;
                case GuardOrderKind.Attack:
                    StopOnce(a, GuardOrderKind.Attack, mover);
                    Attack(order, view, combat);
                    break;
                default:
                    StopOnce(a, order.Kind, mover);
                    break;
            }
            if (combat.Roster.TryGet(order.GuardId, out CombatUnit unit) && !unit.IsDown)
            {
                unit.TrySetState(GuardTactics.CombatStateOf(tactics.ModeOf(order.GuardId)));
            }
        }

        private static void StopOnce(Applied a, GuardOrderKind kind, CharacterMover mover)
        {
            if (a.Kind != kind)
            {
                a.Kind = kind;
                a.Walking = false;
                mover?.Stop();
            }
        }

        private void Attack(GuardOrder order, GuardView view, CombatSystem combat)
        {
            if (!combat.Positions.TryGet(order.Target, out Vector3 target) || !combat.Roster.TryGet(order.GuardId, out CombatUnit unit))
            {
                return;
            }
            Vector3 look = target - view.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f)
            {
                view.transform.rotation = Quaternion.LookRotation(look);
            }
            if (combat.Resolver.CanAttack(order.GuardId, order.Target, Flat(view.transform.position, target)) != AttackResult.Success)
            {
                return; // not ready yet (interval) or out of reach: no key used
            }
            _attackKey = System.Math.Max(_attackKey + 1, unit.LastAttackKey + 1);
            if (combat.Resolver.TryAttack(order.GuardId, order.Target, Flat(view.transform.position, target), _attackKey, out _) == AttackResult.Success)
            {
                AttacksLanded++;
            }
        }

        private void OnMinute(GameMinutePassedEvent e)
        {
            GuardSystem guards = GuardSystem.Current;
            CombatSystem combat = CombatSystem.Current;
            if (guards == null || guards.Tactics == null || guards.Hiring == null || combat == null || combat.Resolver == null)
            {
                return;
            }
            GuardBehaviour rules = guards.Tactics.Rules;
            for (int nRecord = 0; nRecord < guards.Hiring.Guards.Count; nRecord++)
            {
                GuardRecord record = guards.Hiring.Guards[nRecord];
                if (guards.Tactics.ModeOf(record.Id) == GuardMode.Recovering)
                {
                    combat.Resolver.TryHeal(record.Id, rules.HealPerMinute, rules.ResumeHealth);
                }
            }
        }

        private void DropMissing()
        {
            _scratch.Clear();
            foreach (GameId id in _applied.Keys)
            {
                if (!_spawner.TryGetGuard(id, out _))
                {
                    _scratch.Add(id);
                }
            }
            foreach (GameId id in _scratch)
            {
                _applied.Remove(id);
            }
        }

        // A patrol spot guards can walk to from their places at the post (not behind the mine wall, not inside a building).
        private bool IsReachableSpot(Vector3 spot)
        {
            NavMap map = NavMap.Current;
            if (map == null || !map.IsReady || _spawner == null)
            {
                return true; // no map to ask: the walk itself will say
            }
            return map.TrySnap(spot, out Vector3 to) && map.TrySnap(_spawner.PlacePosition(0), out Vector3 from) && map.HasFullPath(from, to);
        }

        private static long CurrentMinute()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            return time != null && time.Clock != null ? time.Clock.TotalMinutes : 0;
        }

        private static float Flat(Vector3 a, Vector3 b) => CombatPositions.FlatDistance(a, b);
    }
}
