using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// One strategy command for all guards (STEP 103): the kind, the spot to hold (MoveTo, DefendVault) and the thief to go for
    /// (Focus). (전략 명령 한 개: 종류·지킬 자리·노릴 도둑)
    /// </summary>
    public readonly struct GuardCommand
    {
        public GuardCommand(GuardCommandKind kind, Vector3 point, GameId target)
        {
            Kind = kind;
            Point = point;
            Target = target;
        }

        public GuardCommandKind Kind { get; }

        /// <summary>The spot to hold (MoveTo, DefendVault).</summary>
        public Vector3 Point { get; }

        /// <summary>The thief to go for (Focus).</summary>
        public GameId Target { get; }

        public static GuardCommand Auto => new GuardCommand(GuardCommandKind.Auto, default, GameId.None);

        public static GuardCommand Retreat => new GuardCommand(GuardCommandKind.Retreat, default, GameId.None);

        public static GuardCommand MoveTo(Vector3 point) => new GuardCommand(GuardCommandKind.MoveTo, point, GameId.None);

        public static GuardCommand DefendVault(Vector3 point) => new GuardCommand(GuardCommandKind.DefendVault, point, GameId.None);

        public static GuardCommand Focus(GameId thief) => new GuardCommand(GuardCommandKind.Focus, default, thief);

        /// <summary>True when the command holds a spot (MoveTo or DefendVault).</summary>
        public bool HoldsSpot => Kind == GuardCommandKind.MoveTo || Kind == GuardCommandKind.DefendVault;

        public override string ToString() => Kind + (HoldsSpot ? " " + Point : Kind == GuardCommandKind.Focus ? " " + Target : "");
    }
}
