using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Makes the thief bodies follow the thieves' decisions (STEP 102). Every frame: tells <see cref="ThiefTactics"/> how each walk went,
    /// collects what every thief knows, the gold vaults (<see cref="RaidTarget"/>) and the standing guards (combat position list), asks
    /// for the orders and carries them out — walk with the thief's <see cref="CharacterMover"/> (slower while running away hurt), stand,
    /// hit back through <see cref="CombatResolver"/>, lie down when caught (gone after <see cref="CaughtSeconds"/>), or leave the map
    /// at the edge (<see cref="ThiefEscapedEvent"/>). Put it next to the <see cref="ThiefSpawner"/>.
    /// STEP 104: the Steal order takes the thief's gold out of the gold vault through the <see cref="Ledger"/> (up to 50 g, one
    /// transaction) and puts the gold sack on its back.
    /// STEP 105: a thief with gold that is caught gives it back the moment it falls (<see cref="StolenGoldLedger.TryRecover"/>, the
    /// sack goes); one that gets away makes the loss final (<see cref="StolenGoldLedger.TryLose"/>); gold that did not fit the vault
    /// is put in when there is room.
    /// STEP 106: each vault's steal time comes from its <see cref="RaidTarget"/> (reinforcement, broken door); a theft breaks the door.
    /// (도둑 판단을 실제 몸 동작으로: 걷기·멈춤·반격·눕기·도주 성공, 금 탈취)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThiefController : MonoBehaviour
    {
        /// <summary>A walk is sent again only when its destination moved farther than this, metres.</summary>
        public const float RepathDistance = 0.5f;

        /// <summary>Game seconds a caught thief lies on the ground before it disappears.</summary>
        public const float CaughtSeconds = 3f;

        private const string LogCategory = "Raid";

        private sealed class Applied
        {
            public ThiefOrderKind Kind = (ThiefOrderKind)(-1);
            public Vector3 Point;
            public bool Walking;
        }

        [Tooltip("Brings the thieves in (and knows the map edge).")]
        [SerializeField] private ThiefSpawner _spawner;

        [Tooltip("Game minutes a thief stays at the vault before it runs.")]
        [Min(0)] [SerializeField] private int _stealMinutes = 10;

        [Tooltip("At this share of its health or less a thief runs away hurt (percent).")]
        [Range(0, 99)] [SerializeField] private int _fleeHealthPercent = 30;

        [Tooltip("Speed of a thief running away hurt (metres per second at 1x; guards walk 2.5).")]
        [Min(0.1f)] [SerializeField] private float _woundedSpeed = 2.0f;

        [Tooltip("Most gold one thief takes from the vault, grams (STEP 104).")]
        [Min(0.001f)] [SerializeField] private float _maxStealGrams = 50f;

        private readonly List<ThiefSense> _senses = new List<ThiefSense>();
        private readonly List<ThiefView> _bodies = new List<ThiefView>();
        private readonly List<VaultSighting> _vaults = new List<VaultSighting>();
        private readonly List<GuardSighting> _guards = new List<GuardSighting>();
        private readonly List<ThiefOrder> _orders = new List<ThiefOrder>();
        private readonly Dictionary<GameId, Applied> _applied = new Dictionary<GameId, Applied>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private long _attackKey;

        public ThiefTactics Tactics { get; private set; }

        /// <summary>Who carries how much stolen gold (STEP 104); made once the inventory is ready.</summary>
        public StolenGoldLedger Ledger { get; private set; }

        /// <summary>Thefts so far (for tests).</summary>
        public int Thefts { get; private set; }

        public ThiefSpawner Spawner => _spawner;

        /// <summary>Thieves that got away so far (for tests).</summary>
        public int Escaped { get; private set; }

        /// <summary>Thieves caught and taken away so far (for tests).</summary>
        public int Caught { get; private set; }

        private void Awake()
        {
            if (_spawner == null)
            {
                _spawner = GetComponent<ThiefSpawner>();
            }
            ThiefBehaviour d = ThiefBehaviour.Default;
            Tactics = new ThiefTactics(new ThiefBehaviour(_stealMinutes, _fleeHealthPercent, _woundedSpeed, d.DefendSeconds, d.ArriveDistance));
            Tactics.PathCheck = CanWalk;
        }

        private void Update()
        {
            CombatSystem combat = CombatSystem.Current;
            if (_spawner == null || combat == null || combat.Resolver == null || combat.Roster == null)
            {
                return;
            }
            EnsureLedger();
            Ledger?.RetryReturns();
            long minute = CurrentMinute();
            double now = combat.Resolver.Now;
            Tactics.SetEdge(_spawner.EdgeMin.x, _spawner.EdgeMin.y, _spawner.EdgeMax.x, _spawner.EdgeMax.y);
            ReportWalks(minute);
            Collect(combat);
            Tactics.Think(now, minute, _senses, _vaults, _guards, _orders);
            for (int i = 0; i < _orders.Count; i++)
            {
                Apply(_orders[i], _bodies[i], combat);
            }
            DropMissing();
        }

        private void ReportWalks(long minute)
        {
            IReadOnlyList<ThiefView> thiefList = _spawner.Thieves;
            for (int nView = 0; nView < thiefList.Count; nView++)
            {
                ThiefView view = thiefList[nView];
                if (!_applied.TryGetValue(view.UnitId, out Applied a) || !a.Walking)
                {
                    continue;
                }
                if (view.Mover.State == MoveState.Arrived)
                {
                    a.Walking = false;
                    Tactics.ReportArrived(view.UnitId, minute);
                }
                else if (view.Mover.State == MoveState.Failed)
                {
                    a.Walking = false;
                    a.Kind = (ThiefOrderKind)(-1);
                    Tactics.ReportMoveFailed(view.UnitId);
                }
            }
        }

        private void Collect(CombatSystem combat)
        {
            _senses.Clear();
            _bodies.Clear();
            _vaults.Clear();
            _guards.Clear();
            IReadOnlyList<ThiefView> thiefList = _spawner.Thieves;
            for (int nView = 0; nView < thiefList.Count; nView++)
            {
                ThiefView view = thiefList[nView];
                if (!combat.Roster.TryGet(view.UnitId, out CombatUnit unit))
                {
                    continue;
                }
                _senses.Add(new ThiefSense
                {
                    Id = unit.Id,
                    Position = view.transform.position,
                    Health = unit.Health,
                    MaxHealth = unit.MaxHealth,
                    AttackRange = unit.Card.AttackRange,
                    IsDown = unit.IsDown,
                    LastHitBy = unit.LastHitBy,
                    LastHitTime = unit.LastHitTime,
                });
                _bodies.Add(view);
            }
            if (RaidTarget.HoldsGold)
            {
                bool hasGold = GoldInVault() > 0;
                for (int nTarget = 0; nTarget < RaidTarget.All.Count; nTarget++)
                {
                    RaidTarget target = RaidTarget.All[nTarget];
                    _vaults.Add(new VaultSighting(target.Key, target.Entrance, hasGold, target.StealMinutes(_stealMinutes, RaidRules.Default)));
                }
            }
            for (int nUnit = 0; nUnit < combat.Roster.All.Count; nUnit++)
            {
                CombatUnit unit = combat.Roster.All[nUnit];
                if (unit.Faction == CombatFaction.Ally && !unit.IsDown && combat.Positions.TryGet(unit.Id, out Vector3 position))
                {
                    _guards.Add(new GuardSighting(unit.Id, position));
                }
            }
        }

        private void Apply(ThiefOrder order, ThiefView view, CombatSystem combat)
        {
            if (!_applied.TryGetValue(order.ThiefId, out Applied a))
            {
                a = new Applied();
                _applied.Add(order.ThiefId, a);
            }
            view.SetWounded(order.Wounded, Tactics.Rules.WoundedSpeed);
            switch (order.Kind)
            {
                case ThiefOrderKind.MoveTo:
                    if (!(a.Kind == ThiefOrderKind.MoveTo && Flat(a.Point, order.Point) <= RepathDistance))
                    {
                        a.Kind = ThiefOrderKind.MoveTo;
                        a.Point = order.Point;
                        a.Walking = true;
                        if (view.Mover.MoveTo(order.Point) != MoveFailure.None)
                        {
                            a.Walking = false;
                            a.Kind = (ThiefOrderKind)(-1);
                            Tactics.ReportMoveFailed(order.ThiefId);
                        }
                    }
                    break;
                case ThiefOrderKind.Attack:
                    StopOnce(a, order.Kind, view);
                    Attack(order, view, combat);
                    break;
                case ThiefOrderKind.LieDown:
                    StopOnce(a, order.Kind, view);
                    view.SetLyingDown(true);
                    Recover(order.ThiefId, view);
                    view.DownSeconds += Time.deltaTime;
                    if (view.DownSeconds >= CaughtSeconds)
                    {
                        Caught++;
                        GameLog.Info(LogCategory, "Caught thief " + order.ThiefId + " taken away.", view);
                        _spawner.Remove(view);
                    }
                    return;
                case ThiefOrderKind.Steal:
                    StopOnce(a, ThiefOrderKind.Hold, view);
                    Steal(order.ThiefId, view);
                    break;
                case ThiefOrderKind.Leave:
                    Escaped++;
                    Lose(order.ThiefId, view);
                    GameLog.Info(LogCategory, "Thief " + order.ThiefId + " got away at " + view.transform.position + ".", view);
                    GameBootstrap.Instance?.Events?.Publish(new ThiefEscapedEvent(order.ThiefId));
                    _spawner.Remove(view);
                    return;
                default:
                    StopOnce(a, order.Kind, view);
                    break;
            }
            if (combat.Roster.TryGet(order.ThiefId, out CombatUnit unit) && !unit.IsDown)
            {
                unit.TrySetState(CombatStateOf(Tactics.ModeOf(order.ThiefId)));
            }
        }

        /// <summary>The combat state that matches a thief mode.</summary>
        public static CombatState CombatStateOf(ThiefMode mode)
        {
            switch (mode)
            {
                case ThiefMode.Approaching:
                    return CombatState.Moving;
                case ThiefMode.Fighting:
                    return CombatState.Attacking;
                case ThiefMode.Fleeing:
                case ThiefMode.Escaped:
                    return CombatState.Retreating;
                case ThiefMode.Down:
                    return CombatState.Down;
                default:
                    return CombatState.Idle;
            }
        }

        private static void StopOnce(Applied a, ThiefOrderKind kind, ThiefView view)
        {
            if (a.Kind != kind)
            {
                a.Kind = kind;
                a.Walking = false;
                view.Mover.Stop();
            }
        }

        private void Attack(ThiefOrder order, ThiefView view, CombatSystem combat)
        {
            if (!combat.Positions.TryGet(order.Target, out Vector3 target) || !combat.Roster.TryGet(order.ThiefId, out CombatUnit unit))
            {
                return;
            }
            Vector3 look = target - view.transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f)
            {
                view.transform.rotation = Quaternion.LookRotation(look);
            }
            float distance = Flat(view.transform.position, target);
            if (combat.Resolver.CanAttack(order.ThiefId, order.Target, distance) != AttackResult.Success)
            {
                return;
            }
            _attackKey = System.Math.Max(_attackKey + 1, unit.LastAttackKey + 1);
            combat.Resolver.TryAttack(order.ThiefId, order.Target, distance, _attackKey, out _);
        }

        // Takes this thief's gold out of the vault (once; nothing from an empty vault) and shows the sack.
        private void Steal(GameId thiefId, ThiefView view)
        {
            InventorySystem inventory = InventorySystem.Current;
            if (Ledger == null || inventory == null)
            {
                return;
            }
            if (Ledger.TrySteal(thiefId, inventory.FindStorageFor(ResourceType.Gold), out long milligrams))
            {
                Thefts++;
                view.SetCarryingGold(true);
                RaidTarget vault = RaidTarget.Find(Tactics.VaultOf(thiefId));
                if (vault != null && !vault.DoorBroken)
                {
                    vault.BreakDoor();
                    GameLog.Info(LogCategory, "The gold vault door is broken: the next thief steals in "
                        + RaidRules.Default.BrokenDoorStealMinutes + " minutes until it is repaired.", vault);
                }
                GameLog.Info(LogCategory, "Thief " + thiefId + " stole " + ResourceUnits.Format(ResourceType.Gold, milligrams) + ".", view);
            }
            else
            {
                GameLog.Info(LogCategory, "Thief " + thiefId + " found no gold to steal.", view);
            }
        }

        // A caught thief gives its gold back (once — the ledger refuses a second time) and drops the sack.
        private void Recover(GameId thiefId, ThiefView view)
        {
            if (Ledger != null && Ledger.TryRecover(thiefId, out long returned))
            {
                long waiting = Ledger.TryGetRecord(thiefId, out TheftRecord record) ? record.Returning : 0;
                GameLog.Info(LogCategory, "Caught thief " + thiefId + " gave back " + ResourceUnits.Format(ResourceType.Gold, returned)
                    + (waiting > 0 ? " (" + ResourceUnits.Format(ResourceType.Gold, waiting) + " waits for room in the vault)." : "."), view);
            }
            view.SetCarryingGold(false);
        }

        // A thief that got away with gold: the loss is final.
        private void Lose(GameId thiefId, ThiefView view)
        {
            if (Ledger != null && Ledger.TryLose(thiefId, out long lost))
            {
                GameLog.Info(LogCategory, "Thief " + thiefId + " got away with " + ResourceUnits.Format(ResourceType.Gold, lost) + ".", view);
            }
        }

        /// <summary>Makes the ledger now if the inventory is ready (STEP 107 loading) and returns it (null when not ready).</summary>
        public StolenGoldLedger PrepareLedger()
        {
            EnsureLedger();
            return Ledger;
        }

        private void EnsureLedger()
        {
            InventorySystem inventory = InventorySystem.Current;
            if (Ledger != null || inventory == null || inventory.Inventory == null)
            {
                return;
            }
            ResourceUnits.TryFromDisplayNearest(_maxStealGrams, out long max);
            Ledger = new StolenGoldLedger(inventory.Inventory, inventory.NewTransactionId, System.Math.Max(1, max),
                GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null);
        }

        private static long GoldInVault()
        {
            InventorySystem inventory = InventorySystem.Current;
            if (inventory == null || inventory.Inventory == null)
            {
                return 0;
            }
            GameId vault = inventory.FindStorageFor(ResourceType.Gold);
            return vault.IsValid ? inventory.Inventory.GetAmount(vault, ResourceType.Gold) : 0;
        }

        private void DropMissing()
        {
            _scratch.Clear();
            foreach (GameId id in _applied.Keys)
            {
                bool present = false;
                IReadOnlyList<ThiefView> thiefList = _spawner.Thieves;
                for (int nView = 0; nView < thiefList.Count; nView++)
                {
                    ThiefView view = thiefList[nView];
                    present |= view.UnitId == id;
                }
                if (!present)
                {
                    _scratch.Add(id);
                }
            }
            foreach (GameId id in _scratch)
            {
                _applied.Remove(id);
            }
        }

        private static bool CanWalk(Vector3 from, Vector3 to)
        {
            NavMap map = NavMap.Current;
            return map == null || !map.IsReady || map.HasFullPath(from, to);
        }

        private static long CurrentMinute()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            return time != null && time.Clock != null ? time.Clock.TotalMinutes : 0;
        }

        private static float Flat(Vector3 a, Vector3 b) => CombatPositions.FlatDistance(a, b);
    }
}
