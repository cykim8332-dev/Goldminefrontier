namespace GoldMineFrontier.AI
{
    /// <summary>
    /// What a person is shown doing (STEP 117), the Animator's "Action" value. The views choose it from the game's state (a miner's
    /// activity, a fighter's combat state); it only changes the look. Move = stand, walk or run by speed.
    /// (사람이 보여 주는 동작: 이동·채굴·휴식·소총·권총 사격·쓰러짐 — 겉모습만)
    /// </summary>
    public enum CharacterAction
    {
        Move = 0,
        Mine = 1,
        Rest = 2,
        ShootRifle = 3,  // a guard, standing (developer decision: guns instead of the baton and fists)
        ShootPistol = 4, // a thief, standing
        Down = 5,   // falls on its back and stays lying until it gets up
    }
}
