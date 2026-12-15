using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>One order from <see cref="GuardTactics"/> for one guard (STEP 101). (경비원 한 명에게 내리는 명령)</summary>
    public readonly struct GuardOrder
    {
        public GuardOrder(GameId guardId, GuardOrderKind kind, Vector3 point, GameId target)
        {
            GuardId = guardId;
            Kind = kind;
            Point = point;
            Target = target;
        }

        public GameId GuardId { get; }
        public GuardOrderKind Kind { get; }

        /// <summary>Where to walk (MoveTo).</summary>
        public Vector3 Point { get; }

        /// <summary>Whom to attack (Attack).</summary>
        public GameId Target { get; }

        public override string ToString() => GuardId + " " + Kind + (Kind == GuardOrderKind.Attack ? " " + Target : Kind == GuardOrderKind.MoveTo ? " " + Point : "");
    }
}
