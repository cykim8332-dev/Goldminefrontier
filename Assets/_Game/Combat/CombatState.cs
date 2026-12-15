namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// What a combat character is doing (STEP 098). Numbers will be stored in save files: only append new states at the end.
    /// (전투 상태: 대기, 이동, 공격, 후퇴, 쓰러짐)
    /// </summary>
    public enum CombatState
    {
        Idle = 0,
        Moving = 1,
        Attacking = 2,
        Retreating = 3,
        Down = 4, // health 0: a guard gets up later, a thief is caught
    }
}
