using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>One order from <see cref="ThiefTactics"/> for one thief (STEP 102). (도둑 한 명에게 내리는 명령)</summary>
    public readonly struct ThiefOrder
    {
        public ThiefOrder(GameId thiefId, ThiefOrderKind kind, Vector3 point, GameId target, bool wounded)
        {
            ThiefId = thiefId;
            Kind = kind;
            Point = point;
            Target = target;
            Wounded = wounded;
        }

        public GameId ThiefId { get; }
        public ThiefOrderKind Kind { get; }

        /// <summary>Where to walk (MoveTo).</summary>
        public Vector3 Point { get; }

        /// <summary>Whom to hit (Attack).</summary>
        public GameId Target { get; }

        /// <summary>True while it runs away hurt (slower, STEP 102 developer decision).</summary>
        public bool Wounded { get; }

        public override string ToString() => ThiefId + " " + Kind + (Kind == ThiefOrderKind.MoveTo ? " " + Point : Kind == ThiefOrderKind.Attack ? " " + Target : "");
    }
}
