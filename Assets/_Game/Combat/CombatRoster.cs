using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// Every combat character in play (STEP 098): adds a character from a valid card with a new id from the game id generator
    /// (Guard#n for allies, Thief#n for enemies) at full health and idle, finds, lists by side, removes, and empties on a new
    /// game. The only place that creates <see cref="CombatUnit"/>s. Not saved yet (STEP 107).
    /// (전투 명단: 카드로 캐릭터 추가, 찾기, 진영별 목록, 빼기, 새 게임 초기화)
    /// </summary>
    public sealed class CombatRoster
    {
        private readonly Func<EntityKind, GameId> _nextId;
        private readonly Dictionary<GameId, CombatUnit> _byId = new Dictionary<GameId, CombatUnit>();
        private readonly List<CombatUnit> _order = new List<CombatUnit>();

        public CombatRoster(Func<EntityKind, GameId> nextId)
        {
            _nextId = nextId ?? throw new ArgumentNullException(nameof(nextId));
        }

        public int Count => _order.Count;

        /// <summary>The characters in the order they were added.</summary>
        public IReadOnlyList<CombatUnit> All => _order;

        /// <summary>
        /// Adds a character made from the card. False (and null) for a missing or invalid card, or when the id generator gives
        /// an id of the wrong kind or one already in the roster.
        /// </summary>
        public bool TryAdd(CombatantDefinition card, out CombatUnit unit)
        {
            unit = null;
            if (card == null || card.Validate().Count > 0)
            {
                return false;
            }
            EntityKind kind = CombatSides.KindOf(card.Faction);
            GameId id = _nextId(kind);
            if (!id.IsValid || id.Kind != kind || _byId.ContainsKey(id))
            {
                return false;
            }
            unit = new CombatUnit(id, card);
            _byId.Add(id, unit);
            _order.Add(unit);
            return true;
        }

        /// <summary>
        /// Puts a saved character back with its own id (STEP 107 loading): health as saved, or lying down (health 0) since
        /// <paramref name="downSinceMinute"/> when that is 0 or more. False for a bad card, an id of the wrong kind or one already here.
        /// </summary>
        public bool TryRestore(CombatantDefinition card, GameId id, int health, long downSinceMinute, out CombatUnit unit)
        {
            unit = null;
            if (card == null || card.Validate().Count > 0 || !id.IsValid || id.Kind != CombatSides.KindOf(card.Faction) || _byId.ContainsKey(id))
            {
                return false;
            }
            unit = new CombatUnit(id, card);
            unit.SetHealth(downSinceMinute >= 0 ? 0 : health); // 0 lies it down
            if (downSinceMinute >= 0)
            {
                unit.DownSinceMinute = downSinceMinute;
            }
            _byId.Add(id, unit);
            _order.Add(unit);
            return true;
        }

        public bool TryGet(GameId id, out CombatUnit unit) => _byId.TryGetValue(id, out unit);

        public bool Contains(GameId id) => _byId.ContainsKey(id);

        /// <summary>The characters of one side, in the order they were added.</summary>
        public List<CombatUnit> OfFaction(CombatFaction faction)
        {
            var list = new List<CombatUnit>();
            foreach (CombatUnit unit in _order)
            {
                if (unit.Faction == faction)
                {
                    list.Add(unit);
                }
            }
            return list;
        }

        /// <summary>Takes the character out. False when it is not in the roster.</summary>
        public bool Remove(GameId id)
        {
            if (!_byId.TryGetValue(id, out CombatUnit unit))
            {
                return false;
            }
            _byId.Remove(id);
            _order.Remove(unit);
            return true;
        }

        /// <summary>A new game starts with no combat characters.</summary>
        public void ResetToNewGame()
        {
            _byId.Clear();
            _order.Clear();
        }
    }
}
