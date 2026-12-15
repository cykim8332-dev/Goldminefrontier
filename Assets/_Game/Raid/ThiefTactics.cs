using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// The thieves' decisions (STEP 102), without Unity bodies so every rule can be tested. Each frame <see cref="Think"/> gets what
    /// every thief knows, the gold vaults it may go for and where the standing guards are, and gives one order per thief:
    /// <list type="bullet">
    /// <item>down → lie down (caught); at the exit → leave the map;</item>
    /// <item>health at or below the flee share → run to the nearest map edge, hurt (slower); a thief running away does not fight;</item>
    /// <item>hit by a guard in reach → hit back, then go on with what it was doing;</item>
    /// <item>otherwise walk to the nearest vault it can reach, stay there the steal time, then run to the nearest edge. A vault
    /// that is gone or cannot be reached is given up for another one; with no vault left it runs.</item>
    /// </list>
    /// STEP 104: a thief that finds the vault empty when it gets there runs at once, empty-handed; when the steal time is over it
    /// gets one <see cref="ThiefOrderKind.Steal"/> order (the gold is taken then, all at once) and runs from the next frame.
    /// Caught or driven off before that, it takes nothing.
    /// (도둑 판단: 창고로 접근·훔치기·도주·반격·제압·목표 변경·접근 불가 처리)
    /// </summary>
    public sealed class ThiefTactics
    {
        private sealed class Memory
        {
            public ThiefMode Mode = ThiefMode.Approaching;
            public ThiefMode Resume = ThiefMode.Approaching;
            public int VaultKey = -1;
            public long StealStartMinute;
            public bool Wounded;
            public Vector3 Exit;
            public int ExitTries;
            public bool GoldChecked;
            public bool StealOrdered;
            public GameId Target;
            public readonly HashSet<int> GivenUp = new HashSet<int>();
        }

        private readonly Dictionary<GameId, Memory> _memory = new Dictionary<GameId, Memory>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private readonly List<Vector3> _exits = new List<Vector3>(4);
        private float _minX = -1f;
        private float _minZ = -1f;
        private float _maxX = 1f;
        private float _maxZ = 1f;

        public ThiefTactics(ThiefBehaviour rules)
        {
            var errors = new List<string>();
            if (!rules.IsValid(errors))
            {
                throw new ArgumentException(string.Join(" ", errors), nameof(rules));
            }
            Rules = rules;
        }

        public ThiefBehaviour Rules { get; }

        /// <summary>Optional "can a thief walk from here to there" check (the scene gives the walking map). Empty = everywhere.</summary>
        public Func<Vector3, Vector3, bool> PathCheck { get; set; }

        /// <summary>The walkable edge of the map (just inside the walls) where thieves come in and leave.</summary>
        public void SetEdge(float minX, float minZ, float maxX, float maxZ)
        {
            _minX = Mathf.Min(minX, maxX);
            _maxX = Mathf.Max(minX, maxX);
            _minZ = Mathf.Min(minZ, maxZ);
            _maxZ = Mathf.Max(minZ, maxZ);
        }

        public ThiefMode ModeOf(GameId thiefId) => _memory.TryGetValue(thiefId, out Memory m) ? m.Mode : ThiefMode.Approaching;

        /// <summary>The vault it goes for or steals from (-1 when none).</summary>
        public int VaultOf(GameId thiefId) => _memory.TryGetValue(thiefId, out Memory m) ? m.VaultKey : -1;

        public bool IsWounded(GameId thiefId) => _memory.TryGetValue(thiefId, out Memory m) && m.Wounded;

        /// <summary>True once this thief got its Steal order (STEP 104; it never gets a second one).</summary>
        public bool StealOrdered(GameId thiefId) => _memory.TryGetValue(thiefId, out Memory m) && m.StealOrdered;

        /// <summary>Where it runs to (valid while fleeing).</summary>
        public Vector3 ExitOf(GameId thiefId) => _memory.TryGetValue(thiefId, out Memory m) ? m.Exit : default;

        /// <summary>The nearest point on the map edge from <paramref name="from"/> (straight out to the closest side).</summary>
        public Vector3 NearestEdgePoint(Vector3 from)
        {
            FillExits(from);
            return _exits[0];
        }

        public void Think(double now, long minute, IReadOnlyList<ThiefSense> thieves, IReadOnlyList<VaultSighting> vaults,
            IReadOnlyList<GuardSighting> guards, List<ThiefOrder> orders)
        {
            if (thieves == null || orders == null)
            {
                throw new ArgumentNullException(thieves == null ? nameof(thieves) : nameof(orders));
            }
            vaults = vaults ?? Array.Empty<VaultSighting>();
            guards = guards ?? Array.Empty<GuardSighting>();
            orders.Clear();
            ForgetMissing(thieves);
            for (int i = 0; i < thieves.Count; i++)
            {
                orders.Add(Decide(thieves[i], now, minute, vaults, guards));
            }
        }

        /// <summary>The thief reached where it was walking: start stealing at the vault, or leave at the edge.</summary>
        public void ReportArrived(GameId thiefId, long minute)
        {
            if (!_memory.TryGetValue(thiefId, out Memory m))
            {
                return;
            }
            if (m.Mode == ThiefMode.Approaching && m.VaultKey >= 0)
            {
                StartStealing(m, minute);
            }
            else if (m.Mode == ThiefMode.Fleeing)
            {
                m.Mode = ThiefMode.Escaped;
            }
        }

        /// <summary>
        /// The thief could not walk where it was told: it gives up that vault (another one next), or runs for the next nearest edge;
        /// after every side failed it leaves where it is.
        /// </summary>
        public void ReportMoveFailed(GameId thiefId)
        {
            if (!_memory.TryGetValue(thiefId, out Memory m))
            {
                return;
            }
            if (m.Mode == ThiefMode.Approaching && m.VaultKey >= 0)
            {
                m.GivenUp.Add(m.VaultKey);
                m.VaultKey = -1;
            }
            else if (m.Mode == ThiefMode.Fleeing)
            {
                m.ExitTries++;
                m.Exit = default;
                if (m.ExitTries >= 4)
                {
                    m.Mode = ThiefMode.Escaped; // no way out found anywhere: it slips away where it stands
                }
            }
        }

        public void Forget(GameId thiefId)
        {
            _memory.Remove(thiefId);
        }

        public void ResetToNewGame()
        {
            _memory.Clear();
        }

        private ThiefOrder Decide(ThiefSense t, double now, long minute, IReadOnlyList<VaultSighting> vaults, IReadOnlyList<GuardSighting> guards)
        {
            Memory m = Mem(t.Id);
            if (t.IsDown)
            {
                m.Mode = ThiefMode.Down;
                return Order(t, m, ThiefOrderKind.LieDown, t.Position, GameId.None);
            }
            if (m.Mode == ThiefMode.Down)
            {
                m.Mode = ThiefMode.Fleeing; // never happens with the thief card (caught thieves stay down); kept safe
            }
            if (m.Mode == ThiefMode.Escaped)
            {
                return Order(t, m, ThiefOrderKind.Leave, t.Position, GameId.None);
            }
            if (!m.Wounded && t.Health <= Rules.FleeHealth(t.MaxHealth))
            {
                StartFleeing(m, true);
            }
            if (m.Mode == ThiefMode.Fleeing)
            {
                return Flee(t, m);
            }
            // hit back at a guard that just hit it from close by
            if (now - t.LastHitTime <= Rules.DefendSeconds && TryFind(guards, t.LastHitBy, out GuardSighting attacker)
                && Distance(t.Position, attacker.Position) <= t.AttackRange + CombatResolver.RangeTolerance)
            {
                if (m.Mode != ThiefMode.Fighting)
                {
                    m.Resume = m.Mode;
                    m.Mode = ThiefMode.Fighting;
                }
                m.Target = attacker.Id;
                return Order(t, m, ThiefOrderKind.Attack, t.Position, attacker.Id);
            }
            if (m.Mode == ThiefMode.Fighting)
            {
                m.Mode = m.Resume;
                m.Target = GameId.None;
            }
            if (m.Mode == ThiefMode.Stealing)
            {
                if (!TryFindVault(vaults, m.VaultKey, out VaultSighting at))
                {
                    m.Mode = ThiefMode.Approaching; // the vault is gone: look for another one
                    m.VaultKey = -1;
                }
                else if (!m.GoldChecked && !at.HasGold)
                {
                    m.GoldChecked = true;
                    StartFleeing(m, false); // nothing to steal: it does not wait (STEP 104 developer decision)
                    return Flee(t, m);
                }
                else if (minute >= m.StealStartMinute + (at.StealMinutes >= 0 ? at.StealMinutes : Rules.StealMinutes))
                {
                    StartFleeing(m, false);
                    if (!m.StealOrdered)
                    {
                        m.StealOrdered = true;
                        return Order(t, m, ThiefOrderKind.Steal, t.Position, GameId.None); // take the gold now, run next frame
                    }
                    return Flee(t, m);
                }
                else
                {
                    m.GoldChecked = true;
                    return Order(t, m, ThiefOrderKind.Hold, t.Position, GameId.None);
                }
            }
            // approaching
            if (!(m.VaultKey >= 0 && !m.GivenUp.Contains(m.VaultKey) && TryFindVault(vaults, m.VaultKey, out VaultSighting vault))
                && !TryChooseVault(t, m, vaults, out vault))
            {
                StartFleeing(m, false); // no vault it can reach: give up the raid
                return Flee(t, m);
            }
            m.VaultKey = vault.Key;
            if (Distance(t.Position, vault.Entrance) <= Rules.ArriveDistance)
            {
                StartStealing(m, minute);
                return Order(t, m, ThiefOrderKind.Hold, t.Position, GameId.None);
            }
            return Order(t, m, ThiefOrderKind.MoveTo, vault.Entrance, GameId.None);
        }

        private ThiefOrder Flee(ThiefSense t, Memory m)
        {
            if (m.Exit == default)
            {
                m.Exit = ChooseExit(t.Position, m.ExitTries);
            }
            if (Distance(t.Position, m.Exit) <= Rules.ArriveDistance)
            {
                m.Mode = ThiefMode.Escaped;
                return Order(t, m, ThiefOrderKind.Leave, t.Position, GameId.None);
            }
            return Order(t, m, ThiefOrderKind.MoveTo, m.Exit, GameId.None);
        }

        private bool TryChooseVault(ThiefSense t, Memory m, IReadOnlyList<VaultSighting> vaults, out VaultSighting best)
        {
            best = default;
            bool found = false;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < vaults.Count; i++)
            {
                VaultSighting v = vaults[i];
                if (m.GivenUp.Contains(v.Key))
                {
                    continue;
                }
                float d = Distance(t.Position, v.Entrance);
                if (d < bestDistance && (PathCheck == null || PathCheck(t.Position, v.Entrance)))
                {
                    bestDistance = d;
                    best = v;
                    found = true;
                }
            }
            return found;
        }

        // The tries-th nearest side that can be walked to (falls back to that side when none can).
        private Vector3 ChooseExit(Vector3 from, int tries)
        {
            FillExits(from);
            int index = Mathf.Clamp(tries, 0, _exits.Count - 1);
            if (PathCheck != null)
            {
                for (int i = index; i < _exits.Count; i++)
                {
                    if (PathCheck(from, _exits[i]))
                    {
                        return _exits[i];
                    }
                }
            }
            return _exits[index];
        }

        private void FillExits(Vector3 from)
        {
            _exits.Clear();
            float x = Mathf.Clamp(from.x, _minX, _maxX);
            float z = Mathf.Clamp(from.z, _minZ, _maxZ);
            _exits.Add(new Vector3(_minX, from.y, z));
            _exits.Add(new Vector3(_maxX, from.y, z));
            _exits.Add(new Vector3(x, from.y, _minZ));
            _exits.Add(new Vector3(x, from.y, _maxZ));
            _exits.Sort((a, b) => Distance(from, a).CompareTo(Distance(from, b)));
        }

        private void StartStealing(Memory m, long minute)
        {
            m.Mode = ThiefMode.Stealing;
            m.StealStartMinute = minute;
            m.GoldChecked = false;
        }

        private static void StartFleeing(Memory m, bool wounded)
        {
            m.Mode = ThiefMode.Fleeing;
            m.Wounded |= wounded;
            m.Target = GameId.None;
            m.Exit = default;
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

        private void ForgetMissing(IReadOnlyList<ThiefSense> thieves)
        {
            _scratch.Clear();
            foreach (GameId id in _memory.Keys)
            {
                bool present = false;
                for (int i = 0; i < thieves.Count && !present; i++)
                {
                    present = thieves[i].Id == id;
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

        private static ThiefOrder Order(ThiefSense t, Memory m, ThiefOrderKind kind, Vector3 point, GameId target) =>
            new ThiefOrder(t.Id, kind, point, target, m.Wounded);

        private static bool TryFind(IReadOnlyList<GuardSighting> guards, GameId id, out GuardSighting guard)
        {
            if (id.IsValid)
            {
                for (int i = 0; i < guards.Count; i++)
                {
                    if (guards[i].Id == id)
                    {
                        guard = guards[i];
                        return true;
                    }
                }
            }
            guard = default;
            return false;
        }

        private static bool TryFindVault(IReadOnlyList<VaultSighting> vaults, int key, out VaultSighting vault)
        {
            for (int i = 0; i < vaults.Count; i++)
            {
                if (vaults[i].Key == key)
                {
                    vault = vaults[i];
                    return true;
                }
            }
            vault = default;
            return false;
        }

        private static float Distance(Vector3 a, Vector3 b) => CombatPositions.FlatDistance(a, b);
    }
}
