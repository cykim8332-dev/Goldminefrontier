namespace GoldMineFrontier.Raid
{
    /// <summary>What the thief's body should do this frame (STEP 102). (도둑 몸에 내리는 명령 종류)</summary>
    public enum ThiefOrderKind
    {
        Hold = 0,    // stand where it is
        MoveTo = 1,  // walk (or run away) to the point
        Attack = 2,  // stand and hit the target
        LieDown = 3, // caught: lie on the ground, then disappear
        Leave = 4,   // escaped at the edge: leave the map now
        Steal = 5,   // STEP 104: the steal time is over — take the gold out of the vault now (it runs from the next frame)
    }
}
