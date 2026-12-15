namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// What a guard is doing (STEP 101), shown in the guard post window. Numbers may be saved later: only append at the end.
    /// (경비원이 지금 하는 일: 순찰·추적·전투·후퇴·회복·쓰러짐·미지급·복귀·명령 자리 지킴·명령 후퇴)
    /// </summary>
    public enum GuardMode
    {
        Patrolling = 0, // walking to a spot in the zone or waiting there
        Chasing = 1,    // walking after a thief
        Fighting = 2,   // attacking a thief in reach
        Retreating = 3, // health low: walking back to its place at the post
        Recovering = 4, // resting at the post, health comes back
        Down = 5,       // health 0: lying down until it gets up
        Unpaid = 6,     // wages owed: stands still
        Returning = 7,  // gave up a chase: walking back into the zone
        Guarding = 8,   // STEP 103 command: walking to the spot it was told to hold (a tapped spot or the gold vault) or standing there
        Withdrawn = 9,  // STEP 103 Retreat command: walking back to its place at the post or standing there, not fighting
    }
}
