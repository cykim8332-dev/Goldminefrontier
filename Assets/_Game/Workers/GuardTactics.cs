using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The guards' decisions (STEP 101), without Unity bodies so every rule can be tested. Each frame <see cref="Think"/> gets
    /// what every hired guard knows and where the standing thieves are, and gives one order per guard:
    /// <list type="bullet">
    /// <item>down → lie down (it gets up through the combat system after its recovery time); unpaid → stand still;</item>
    /// <item>health at or below the retreat health → walk back to its place at the post and rest there until the resume health
    /// (the healing itself is done by the combat system); hit while retreating or resting by a thief in reach → fight back;</item>
    /// <item>a thief within the spot radius, or inside the zone with this guard the nearest free guard → chase it, attack in
    /// reach; a thief farther than the chase limit from the post is let go (walk back into the zone);</item>
    /// <item>otherwise patrol: walk to a random spot in the zone, wait there 5–10 game minutes, pick the next spot.</item>
    /// </list>
    /// When a walk fails (<see cref="ReportMoveFailed"/>) a patrolling guard picks another spot (after <see cref="PatrolRetrySeconds"/>) and a chasing guard leaves that
    /// thief alone for the ignore time and walks back.
    /// STEP 103: the player's strategy command for all guards (<see cref="SetCommand"/>) replaces patrol and the zone rules —
    /// MoveTo / DefendVault: walk to the spot and hold it (guards stand side by side), fight thieves within the spot radius of it
    /// and let them go at the chase margin beyond; Focus: every guard goes for that thief anywhere, back to Auto when it is caught or
    /// gone; Retreat: walk back to its place at the post and stand there, only hitting back. Down, unpaid and the low-health retreat
    /// still come first (a guard that rested back to the resume health follows the command again).
    /// (경비원 판단: 쓰러짐·미지급·후퇴·회복·반격·발견·추적·공격·포기·순찰, 길 실패 처리, STEP 103 전략 명령)
    /// </summary>
    public sealed class GuardTactics
    {
        private sealed class Memory
        {
            public GuardMode Mode = GuardMode.Patrolling;
            public GameId Target;
            public bool Defending;
            public bool HasPoint;
            public Vector3 Point;
            public long WaitUntilMinute = long.MinValue;
            public double RestingSince = double.MinValue;
            public double HoldUntil = double.MinValue;
            public double PatrolRetryAt = double.MinValue;
            public readonly Dictionary<GameId, double> IgnoreUntil = new Dictionary<GameId, double>();
        }

        private readonly Dictionary<GameId, Memory> _memory = new Dictionary<GameId, Memory>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private readonly GameRandom _random;
        private IReadOnlyList<GuardSense> _guards;

        public GuardTactics(GuardBehaviour rules, GameRandom random)
        {
            var errors = new List<string>();
            if (!rules.IsValid(errors))
            {
                throw new ArgumentException(string.Join(" ", errors), nameof(rules));
            }
            Rules = rules;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public GuardBehaviour Rules { get; }

        public Vector3 ZoneCenter { get; private set; }

        public float ZoneRadius { get; private set; }

        /// <summary>
        /// Optional check for patrol spots (the scene gives "a guard can walk there"): spots it refuses are not picked, so guards
        /// do not try spots behind the mine wall or inside buildings. Empty = every spot in the zone.
        /// </summary>
        public Func<Vector3, bool> SpotFilter { get; set; }

        /// <summary>Spots tried for one patrol spot before taking the last one anyway.</summary>
        public const int SpotTries = 12;

        /// <summary>A thief farther than this from the post is not chased, metres (zone radius + chase margin).</summary>
        public float ChaseLimit => ZoneRadius + Rules.ChaseMargin;

        /// <summary>After a walk under a command fails, the guard stands this long before trying again, combat seconds.</summary>
        public const double CommandRetrySeconds = 2.0;

        /// <summary>
        /// After a patrol or return walk fails, the guard stands this long before picking another spot, combat seconds (STEP 131:
        /// a guard shut in by buildings no longer tries a new spot every frame). A thief is still chased while it waits.
        /// </summary>
        public const double PatrolRetrySeconds = 1.0;

        /// <summary>Guards holding a spot stand this far apart (the first on the spot, the others left, right and in front), metres.</summary>
        public const float StandSpacing = 1.2f;

        /// <summary>The player's current command for all guards (STEP 103); Auto when there is none.</summary>
        public GuardCommand Command { get; private set; } = GuardCommand.Auto;

        /// <summary>A thief farther than this from the held spot is let go, metres (spot radius + chase margin).</summary>
        public float HoldChaseLimit => Rules.SpotRadius + Rules.ChaseMargin;

        /// <summary>
        /// Gives every guard a new command (STEP 103; Auto cancels it). Guards that are down, unpaid or resting finish that first.
        /// False (nothing changes) for a Focus without a thief.
        /// </summary>
        public bool SetCommand(GuardCommand command)
        {
            if (command.Kind == GuardCommandKind.Focus && !command.Target.IsValid)
            {
                return false;
            }
            Command = command;
            foreach (Memory m in _memory.Values)
            {
                m.HoldUntil = double.MinValue;
                if (m.Mode != GuardMode.Down && m.Mode != GuardMode.Unpaid && !IsResting(m))
                {
                    Clear(m, GuardMode.Patrolling);
                }
            }
            return true;
        }

        /// <summary>Where the guard at <paramref name="index"/> (hiring order) stands when holding <paramref name="spot"/>.</summary>
        public static Vector3 StandPoint(Vector3 spot, int index)
        {
            switch (index % 4)
            {
                case 1:
                    return spot + new Vector3(-StandSpacing, 0f, 0f);
                case 2:
                    return spot + new Vector3(StandSpacing, 0f, 0f);
                case 3:
                    return spot + new Vector3(0f, 0f, StandSpacing);
                default:
                    return spot;
            }
        }

        /// <summary>Sets the guard zone (the guard post and its radius).</summary>
        public void SetZone(Vector3 center, float radius)
        {
            ZoneCenter = center;
            ZoneRadius = Mathf.Max(0f, radius);
        }

        public bool IsInZone(Vector3 point) => CombatPositions.FlatDistance(point, ZoneCenter) <= ZoneRadius;

        public GuardMode ModeOf(GameId guardId) => _memory.TryGetValue(guardId, out Memory m) ? m.Mode : GuardMode.Patrolling;

        /// <summary>The thief this guard is after (None when it is not chasing or fighting).</summary>
        public GameId TargetOf(GameId guardId) => _memory.TryGetValue(guardId, out Memory m) ? m.Target : GameId.None;

        /// <summary>The patrol spot it walks to or waits at (false when it has none now).</summary>
        public bool TryGetPatrolPoint(GameId guardId, out Vector3 point)
        {
            if (_memory.TryGetValue(guardId, out Memory m) && m.HasPoint)
            {
                point = m.Point;
                return true;
            }
            point = default;
            return false;
        }

        /// <summary>True while this guard leaves the thief alone after failing to reach it.</summary>
        public bool IsIgnoring(GameId guardId, GameId threatId, double now) =>
            _memory.TryGetValue(guardId, out Memory m) && m.IgnoreUntil.TryGetValue(threatId, out double until) && now < until;

        /// <summary>The combat state that matches a guard mode (kept on the guard's combat character).</summary>
        public static CombatState CombatStateOf(GuardMode mode)
        {
            switch (mode)
            {
                case GuardMode.Chasing:
                case GuardMode.Patrolling:
                case GuardMode.Returning:
                case GuardMode.Guarding:
                    return CombatState.Moving;
                case GuardMode.Fighting:
                    return CombatState.Attacking;
                case GuardMode.Retreating:
                case GuardMode.Withdrawn:
                    return CombatState.Retreating;
                case GuardMode.Down:
                    return CombatState.Down;
                default:
                    return CombatState.Idle;
            }
        }

        /// <summary>
        /// One decision for every guard in <paramref name="guards"/> (written to <paramref name="orders"/>, same order).
        /// <paramref name="now"/> is the combat clock (seconds), <paramref name="minute"/> the game minute.
        /// </summary>
        public void Think(double now, long minute, IReadOnlyList<GuardSense> guards, IReadOnlyList<ThreatSense> threats, List<GuardOrder> orders)
        {
            if (guards == null || orders == null)
            {
                throw new ArgumentNullException(guards == null ? nameof(guards) : nameof(orders));
            }
            threats = threats ?? Array.Empty<ThreatSense>();
            orders.Clear();
            ForgetMissing(guards);
            if (Command.Kind == GuardCommandKind.Focus && !TryFind(threats, Command.Target, out _))
            {
                SetCommand(GuardCommand.Auto); // the thief was caught, got away or went down: the guards go on on their own
            }
            _guards = guards;
            // first the guards' own state (down, unpaid, retreat), so "nearest free guard" below sees this frame's modes
            for (int i = 0; i < guards.Count; i++)
            {
                UpdateSelf(guards[i], now);
            }
            for (int i = 0; i < guards.Count; i++)
            {
                orders.Add(Decide(guards[i], i, now, minute, threats));
            }
            _guards = null;
        }

        /// <summary>The guard reached the spot it was walking to: wait there, or start resting at the post.</summary>
        public void ReportArrived(GameId guardId, long minute)
        {
            if (!_memory.TryGetValue(guardId, out Memory m))
            {
                return;
            }
            if ((m.Mode == GuardMode.Patrolling || m.Mode == GuardMode.Returning) && m.HasPoint)
            {
                m.Mode = GuardMode.Patrolling;
                m.HasPoint = false;
                m.WaitUntilMinute = minute + _random.Range(Rules.PatrolWaitMinMinutes, Rules.PatrolWaitMaxMinutes);
            }
            else if (m.Mode == GuardMode.Retreating)
            {
                m.Mode = GuardMode.Recovering;
            }
        }

        /// <summary>
        /// The guard could not walk where it was told: a patrolling guard picks another spot; a chasing guard leaves that thief
        /// alone for the ignore time and walks back into the zone; a retreating guard rests where it is.
        /// </summary>
        public void ReportMoveFailed(GameId guardId, double now)
        {
            if (!_memory.TryGetValue(guardId, out Memory m))
            {
                return;
            }
            switch (m.Mode)
            {
                case GuardMode.Chasing when Command.Kind == GuardCommandKind.Focus:
                case GuardMode.Guarding:
                case GuardMode.Withdrawn:
                    m.HoldUntil = now + CommandRetrySeconds; // stand a moment, then try again
                    break;
                case GuardMode.Chasing:
                    if (m.Target.IsValid)
                    {
                        m.IgnoreUntil[m.Target] = now + Rules.IgnoreSeconds;
                    }
                    m.Target = GameId.None;
                    m.Mode = GuardMode.Returning;
                    m.HasPoint = false;
                    m.WaitUntilMinute = long.MinValue;
                    break;
                case GuardMode.Patrolling:
                case GuardMode.Returning:
                    m.HasPoint = false;
                    m.WaitUntilMinute = long.MinValue;
                    m.PatrolRetryAt = now + PatrolRetrySeconds; // stand a moment, then pick another spot
                    break;
                case GuardMode.Retreating:
                    m.Mode = GuardMode.Recovering;
                    break;
            }
        }

        /// <summary>Forgets a guard (fired).</summary>
        public void Forget(GameId guardId)
        {
            _memory.Remove(guardId);
        }

        /// <summary>A new game: no guard memories.</summary>
        public void ResetToNewGame()
        {
            _memory.Clear();
            Command = GuardCommand.Auto;
        }

        private Memory Mem(GameId id)
        {
            if (!_memory.TryGetValue(id, out Memory m))
            {
                m = new Memory();
                _memory.Add(id, m);
            }
            return m;
        }

        private void ForgetMissing(IReadOnlyList<GuardSense> guards)
        {
            _scratch.Clear();
            foreach (GameId id in _memory.Keys)
            {
                bool present = false;
                for (int i = 0; i < guards.Count && !present; i++)
                {
                    present = guards[i].Id == id;
                }
                if (!present)
                {
                    _scratch.Add(id);
                }
            }
            foreach (GameId id in _scratch)
            {
                _memory.Remove(id);
            }
        }

        private void UpdateSelf(GuardSense g, double now)
        {
            Memory m = Mem(g.Id);
            if (g.IsDown)
            {
                Clear(m, GuardMode.Down);
                return;
            }
            if (m.Mode == GuardMode.Down)
            {
                Clear(m, GuardMode.Patrolling); // got up: back on patrol at once
            }
            if (g.IsUnpaid)
            {
                Clear(m, GuardMode.Unpaid);
                return;
            }
            if (m.Mode == GuardMode.Unpaid)
            {
                Clear(m, GuardMode.Patrolling);
            }
            if (!IsResting(m) && g.Health <= Rules.RetreatHealth)
            {
                Clear(m, GuardMode.Retreating);
                m.RestingSince = now; // only hits after this make it fight back (it first gets away from the fight it was in)
            }
            if (m.Mode == GuardMode.Recovering && g.Health >= Rules.ResumeHealth)
            {
                Clear(m, GuardMode.Patrolling);
            }
        }

        private GuardOrder Decide(GuardSense g, int index, double now, long minute, IReadOnlyList<ThreatSense> threats)
        {
            Memory m = Mem(g.Id);
            switch (m.Mode)
            {
                case GuardMode.Down:
                    return new GuardOrder(g.Id, GuardOrderKind.LieDown, g.Position, GameId.None);
                case GuardMode.Unpaid:
                    return Hold(g);
            }
            if (IsResting(m))
            {
                // fight back against a thief that hit it from close by after it began to retreat
                if (g.LastHitTime > m.RestingSince && now - g.LastHitTime <= Rules.DefendSeconds && TryFind(threats, g.LastHitBy, out ThreatSense attacker)
                    && Distance(g.Position, attacker.Position) <= g.AttackRange + CombatResolver.RangeTolerance)
                {
                    m.Mode = GuardMode.Fighting;
                    m.Defending = true;
                    m.Target = attacker.Id;
                    return new GuardOrder(g.Id, GuardOrderKind.Attack, g.Position, attacker.Id);
                }
                if (m.Defending)
                {
                    m.Defending = false;
                    m.Target = GameId.None;
                    m.Mode = g.Health >= Rules.ResumeHealth ? GuardMode.Patrolling : GuardMode.Retreating;
                }
                if (m.Mode == GuardMode.Recovering)
                {
                    return Hold(g);
                }
                if (m.Mode == GuardMode.Retreating)
                {
                    if (Distance(g.Position, g.Home) <= Rules.RestDistance)
                    {
                        m.Mode = GuardMode.Recovering;
                        return Hold(g);
                    }
                    return new GuardOrder(g.Id, GuardOrderKind.MoveTo, g.Home, GameId.None);
                }
            }
            switch (Command.Kind)
            {
                case GuardCommandKind.MoveTo:
                case GuardCommandKind.DefendVault:
                    return DecideHold(g, m, StandPoint(Command.Point, index), now, threats);
                case GuardCommandKind.Focus:
                    return DecideFocus(g, m, now, threats);
                case GuardCommandKind.Retreat:
                    return DecideWithdraw(g, m, now, threats);
            }
            if (TryChooseTarget(g, m, now, threats, out ThreatSense target))
            {
                m.Target = target.Id;
                m.HasPoint = false;
                if (Distance(g.Position, target.Position) <= g.AttackRange + CombatResolver.RangeTolerance)
                {
                    m.Mode = GuardMode.Fighting;
                    return new GuardOrder(g.Id, GuardOrderKind.Attack, g.Position, target.Id);
                }
                m.Mode = GuardMode.Chasing;
                return new GuardOrder(g.Id, GuardOrderKind.MoveTo, target.Position, target.Id);
            }
            if (m.Mode == GuardMode.Chasing || m.Mode == GuardMode.Fighting)
            {
                // the thief is caught, gone or out of reach: walk back into the zone
                m.Target = GameId.None;
                m.Mode = GuardMode.Returning;
                m.HasPoint = false;
                m.WaitUntilMinute = long.MinValue;
            }
            if (!m.HasPoint)
            {
                if (minute < m.WaitUntilMinute)
                {
                    m.Mode = GuardMode.Patrolling;
                    return Hold(g);
                }
                if (now < m.PatrolRetryAt)
                {
                    return Hold(g); // the last walk failed: wait a moment before the next spot
                }
                m.Point = PickPatrolPoint();
                m.HasPoint = true;
            }
            return new GuardOrder(g.Id, GuardOrderKind.MoveTo, m.Point, GameId.None);
        }

        // MoveTo / DefendVault: fight a thief near the held spot, otherwise walk to this guard's place there and stand.
        private GuardOrder DecideHold(GuardSense g, Memory m, Vector3 stand, double now, IReadOnlyList<ThreatSense> threats)
        {
            if (TryChooseHoldTarget(g, m, now, threats, out ThreatSense target))
            {
                return GoFor(g, m, target);
            }
            m.Target = GameId.None;
            m.Mode = GuardMode.Guarding;
            if (now < m.HoldUntil || Distance(g.Position, stand) <= Rules.RestDistance)
            {
                return Hold(g);
            }
            return new GuardOrder(g.Id, GuardOrderKind.MoveTo, stand, GameId.None);
        }

        // Focus: go for the command's thief wherever it is.
        private GuardOrder DecideFocus(GuardSense g, Memory m, double now, IReadOnlyList<ThreatSense> threats)
        {
            if (!TryFind(threats, Command.Target, out ThreatSense target))
            {
                return Hold(g);
            }
            if (now < m.HoldUntil && Distance(g.Position, target.Position) > g.AttackRange + CombatResolver.RangeTolerance)
            {
                m.Target = target.Id;
                m.Mode = GuardMode.Chasing;
                return Hold(g);
            }
            return GoFor(g, m, target);
        }

        // Retreat: hit back a thief that just hit it from close by, otherwise walk to its place at the post and stand there.
        private GuardOrder DecideWithdraw(GuardSense g, Memory m, double now, IReadOnlyList<ThreatSense> threats)
        {
            if (g.LastHitTime >= 0 && now - g.LastHitTime <= Rules.DefendSeconds && TryFind(threats, g.LastHitBy, out ThreatSense attacker)
                && Distance(g.Position, attacker.Position) <= g.AttackRange + CombatResolver.RangeTolerance)
            {
                m.Mode = GuardMode.Fighting;
                m.Target = attacker.Id;
                return new GuardOrder(g.Id, GuardOrderKind.Attack, g.Position, attacker.Id);
            }
            m.Target = GameId.None;
            m.Mode = GuardMode.Withdrawn;
            if (now < m.HoldUntil || Distance(g.Position, g.Home) <= Rules.RestDistance)
            {
                return Hold(g);
            }
            return new GuardOrder(g.Id, GuardOrderKind.MoveTo, g.Home, GameId.None);
        }

        // Attack the thief in reach, or walk after it.
        private GuardOrder GoFor(GuardSense g, Memory m, ThreatSense target)
        {
            m.Target = target.Id;
            m.HasPoint = false;
            if (Distance(g.Position, target.Position) <= g.AttackRange + CombatResolver.RangeTolerance)
            {
                m.Mode = GuardMode.Fighting;
                return new GuardOrder(g.Id, GuardOrderKind.Attack, g.Position, target.Id);
            }
            m.Mode = GuardMode.Chasing;
            return new GuardOrder(g.Id, GuardOrderKind.MoveTo, target.Position, target.Id);
        }

        // Keeps the current thief while it is within the hold chase limit of the spot; otherwise the nearest thief within the spot radius of it.
        private bool TryChooseHoldTarget(GuardSense g, Memory m, double now, IReadOnlyList<ThreatSense> threats, out ThreatSense target)
        {
            Vector3 spot = Command.Point;
            if (m.Target.IsValid && TryFind(threats, m.Target, out target) && Distance(target.Position, spot) <= HoldChaseLimit && !Ignoring(m, target.Id, now))
            {
                return true;
            }
            bool found = false;
            float best = float.MaxValue;
            target = default;
            for (int i = 0; i < threats.Count; i++)
            {
                ThreatSense t = threats[i];
                if (Distance(t.Position, spot) > Rules.SpotRadius || Ignoring(m, t.Id, now))
                {
                    continue;
                }
                float d = Distance(g.Position, t.Position);
                if (d < best)
                {
                    best = d;
                    target = t;
                    found = true;
                }
            }
            return found;
        }

        private static bool Ignoring(Memory m, GameId threatId, double now) => m.IgnoreUntil.TryGetValue(threatId, out double until) && now < until;

        // Keeps the current thief while it can still be chased; otherwise the nearest thief this guard sees (within the spot
        // radius) or must take (inside the zone, this guard the nearest free one).
        private bool TryChooseTarget(GuardSense g, Memory m, double now, IReadOnlyList<ThreatSense> threats, out ThreatSense target)
        {
            if (m.Target.IsValid && TryFind(threats, m.Target, out target) && CanChase(g.Id, m, target, now))
            {
                return true;
            }
            bool found = false;
            float best = float.MaxValue;
            target = default;
            for (int i = 0; i < threats.Count; i++)
            {
                ThreatSense t = threats[i];
                if (!CanChase(g.Id, m, t, now))
                {
                    continue;
                }
                float d = Distance(g.Position, t.Position);
                bool mine = d <= Rules.SpotRadius || (IsInZone(t.Position) && NearestFreeGuard(t, now) == g.Id);
                if (mine && d < best)
                {
                    best = d;
                    target = t;
                    found = true;
                }
            }
            return found;
        }

        private bool CanChase(GameId guardId, Memory m, ThreatSense t, double now) =>
            Distance(t.Position, ZoneCenter) <= ChaseLimit
            && !(m.IgnoreUntil.TryGetValue(t.Id, out double until) && now < until);

        private GameId NearestFreeGuard(ThreatSense t, double now)
        {
            GameId nearest = GameId.None;
            float best = float.MaxValue;
            for (int i = 0; i < _guards.Count; i++)
            {
                GuardSense other = _guards[i];
                Memory om = Mem(other.Id);
                if (om.Mode == GuardMode.Down || om.Mode == GuardMode.Unpaid || IsResting(om) || IsIgnoring(other.Id, t.Id, now))
                {
                    continue;
                }
                float d = Distance(other.Position, t.Position);
                if (d < best)
                {
                    best = d;
                    nearest = other.Id;
                }
            }
            return nearest;
        }

        private Vector3 PickPatrolPoint()
        {
            Vector3 spot = RandomSpot();
            for (int i = 1; i < SpotTries && SpotFilter != null && !SpotFilter(spot); i++)
            {
                spot = RandomSpot();
            }
            return spot;
        }

        private Vector3 RandomSpot()
        {
            // even spread over the disc, kept a little inside the edge
            float angle = _random.Range(0, 3599) * (Mathf.PI / 1800f);
            float u = _random.Range(0, 10000) / 10000f;
            float r = ZoneRadius * 0.9f * Mathf.Sqrt(u);
            return new Vector3(ZoneCenter.x + Mathf.Cos(angle) * r, ZoneCenter.y, ZoneCenter.z + Mathf.Sin(angle) * r);
        }

        private static bool IsResting(Memory m) =>
            m.Mode == GuardMode.Retreating || m.Mode == GuardMode.Recovering || (m.Mode == GuardMode.Fighting && m.Defending);

        private static void Clear(Memory m, GuardMode mode)
        {
            m.Mode = mode;
            m.Target = GameId.None;
            m.Defending = false;
            m.HasPoint = false;
            m.WaitUntilMinute = long.MinValue;
        }

        private static GuardOrder Hold(GuardSense g) => new GuardOrder(g.Id, GuardOrderKind.Hold, g.Position, GameId.None);

        private static bool TryFind(IReadOnlyList<ThreatSense> threats, GameId id, out ThreatSense threat)
        {
            if (id.IsValid)
            {
                for (int i = 0; i < threats.Count; i++)
                {
                    if (threats[i].Id == id)
                    {
                        threat = threats[i];
                        return true;
                    }
                }
            }
            threat = default;
            return false;
        }

        private static float Distance(Vector3 a, Vector3 b) => CombatPositions.FlatDistance(a, b);
    }
}
