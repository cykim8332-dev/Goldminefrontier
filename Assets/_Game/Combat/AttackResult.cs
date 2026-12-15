namespace GoldMineFrontier.Combat
{
    /// <summary>Outcome of one attack attempt (STEP 099). (공격 시도 결과)</summary>
    public enum AttackResult
    {
        Success = 0,
        NotFound = 1,     // attacker or target is not in the roster
        NotEnemy = 2,     // same side, or itself
        AttackerDown = 3, // a down character cannot attack
        TargetDown = 4,   // already down: no more hits
        OutOfRange = 5,   // farther than the attacker's reach
        NotReady = 6,     // the time between attacks has not passed yet
        Duplicate = 7,    // this attack (key) was already applied
        Invalid = 8,      // bad distance or attack key
    }
}
