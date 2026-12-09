namespace GoldMineFrontier.AI
{
    /// <summary>Why a move did not start or was given up (STEP 061). (이동 실패 이유)</summary>
    public enum MoveFailure
    {
        None = 0,

        /// <summary>The walkable map is not ready, or the character is not standing on it.</summary>
        NoNavMesh = 1,

        /// <summary>The destination is not on the walkable map (inside a building, outside the ground).</summary>
        TargetOffMap = 2,

        /// <summary>The destination is walkable but no path leads there (walled off).</summary>
        Unreachable = 3,

        /// <summary>The path broke on the way (something now blocks it) and no full path is left.</summary>
        Blocked = 4,

        /// <summary>Did not get closer for a while (pushed against something).</summary>
        Stuck = 5,
    }
}
