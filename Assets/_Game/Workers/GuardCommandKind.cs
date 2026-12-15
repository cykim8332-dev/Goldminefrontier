namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The player's order for all guards together (STEP 103 — developer decision: one command for every guard, from the guard post
    /// window). Numbers may be saved later: only append at the end. (플레이어가 경비원 전원에게 내리는 전략 명령)
    /// </summary>
    public enum GuardCommandKind
    {
        Auto = 0,        // no command: patrol and fight on their own (also "cancel the command")
        MoveTo = 1,      // walk to a spot the player tapped and hold it, fighting thieves near it
        DefendVault = 2, // walk to the gold vault and hold it, fighting thieves near it
        Focus = 3,       // every guard goes for one thief (the one nearest the gold vault); back to Auto when it is gone
        Retreat = 4,     // stop fighting, walk back to the post and stand there (only hit back)
    }
}
