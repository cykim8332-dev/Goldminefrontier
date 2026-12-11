namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// What happened to an ore vein, carried by <see cref="VeinChangedEvent"/> (STEP 046).
    /// (광맥에 일어난 변화의 종류)
    /// </summary>
    public enum VeinChange
    {
        None = 0,
        Created = 1,
        OreTaken = 2,
        Depleted = 3,
        Stopped = 4,
        Resumed = 5,
        WorkerAdded = 6,
        WorkerRemoved = 7,

        /// <summary>STEP 071: an excavator was put on the vein (EquipmentId says which).</summary>
        EquipmentAdded = 8,

        /// <summary>STEP 071: the excavator left the vein.</summary>
        EquipmentRemoved = 9,
    }
}
