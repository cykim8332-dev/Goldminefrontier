namespace GoldMineFrontier.AI
{
    /// <summary>What a <see cref="CharacterMover"/> is doing (STEP 061). (이동 상태)</summary>
    public enum MoveState
    {
        /// <summary>Standing, no destination.</summary>
        Idle = 0,

        /// <summary>Walking to a destination.</summary>
        Moving = 1,

        /// <summary>Reached the destination.</summary>
        Arrived = 2,

        /// <summary>Gave up; see <see cref="CharacterMover.Failure"/>.</summary>
        Failed = 3,
    }
}
