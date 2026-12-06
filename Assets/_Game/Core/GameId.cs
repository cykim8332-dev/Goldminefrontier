using System;
using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Unique, save-safe identifier for a game object (worker, vein, building, transaction ...).
    /// Systems refer to each other by GameId instead of holding object references (PROJECT_STRUCTURE 4.4-3).
    /// Value 0 / kind None means "no entity". Create new ids only through <see cref="IdGenerator"/>.
    /// (게임 개체의 고유 번호. 종류 + 숫자. 예: Worker#12)
    /// </summary>
    [Serializable]
    public struct GameId : IEquatable<GameId>
    {
        [SerializeField] private EntityKind _kind;
        [SerializeField] private long _value;

        public static readonly GameId None = default;

        /// <summary>Use IdGenerator for new ids. This constructor is for restoring saved data and tests.</summary>
        public GameId(EntityKind kind, long value)
        {
            _kind = kind;
            _value = value;
        }

        public EntityKind Kind => _kind;

        public long Value => _value;

        /// <summary>True when the id has a real kind and a positive number.</summary>
        public bool IsValid => _kind != EntityKind.None && _value > 0;

        public bool Equals(GameId other) => _kind == other._kind && _value == other._value;

        public override bool Equals(object obj) => obj is GameId other && Equals(other);

        public override int GetHashCode() => ((int)_kind * 397) ^ _value.GetHashCode();

        public static bool operator ==(GameId a, GameId b) => a.Equals(b);

        public static bool operator !=(GameId a, GameId b) => !a.Equals(b);

        public override string ToString() => IsValid ? _kind + "#" + _value : "None";
    }
}
