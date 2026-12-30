namespace GoldMineFrontier.UI
{
    /// <summary>
    /// How many visual effects the game shows (STEP 124-A, developer decision: High / Low / Off, chosen in the Stats window and kept on the
    /// phone apart from the save file). (효과 품질: 높음·낮음·끔)
    /// </summary>
    public enum EffectQuality
    {
        /// <summary>Every effect.</summary>
        High = 0,

        /// <summary>Short bursts with half the bits; the steady dust (mining, crusher) is off.</summary>
        Low = 1,

        /// <summary>No production effects.</summary>
        Off = 2,
    }
}
