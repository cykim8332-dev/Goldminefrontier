namespace GoldMineFrontier.Workers
{
    /// <summary>What the guard's body should do this frame (STEP 101). (경비원 몸에 내리는 명령 종류)</summary>
    public enum GuardOrderKind
    {
        Hold = 0,    // stand where it is
        MoveTo = 1,  // walk to the point
        Attack = 2,  // stand and attack the target
        LieDown = 3, // down: lie on the ground
    }
}
