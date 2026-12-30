namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The steady work sounds in the world (STEP 125-B): each plays in a loop while its machine or miners work, louder near the middle of the
    /// screen (<see cref="AudioRules.DistanceVolume"/>). (기계·채굴 반복 소리: 굴착기·트럭·쇄석기·곡괭이)
    /// </summary>
    public enum LoopSound
    {
        /// <summary>An excavator digging a vein.</summary>
        Excavator = 0,

        /// <summary>A dump truck driving.</summary>
        Truck = 1,

        /// <summary>The crusher crushing.</summary>
        Crusher = 2,

        /// <summary>Miners digging a vein with pickaxes.</summary>
        Pickaxe = 3,
    }
}
