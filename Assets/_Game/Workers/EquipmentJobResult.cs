namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Outcome of sending an excavator to a vein or calling it back (STEP 071). Anything but Success changes nothing.
    /// (굴착기 배정·회수 결과: Success가 아니면 아무것도 바뀌지 않음)
    /// </summary>
    public enum EquipmentJobResult
    {
        Success = 0,
        UnknownVein = 1,
        UnknownEquipment = 2,

        /// <summary>The machine is not an excavator (trucks haul, they do not dig).</summary>
        NotExcavator = 3,

        /// <summary>Every excavator already works a vein or cannot run (no machine to send).</summary>
        NoFreeExcavator = 4,

        VeinDepleted = 5,

        /// <summary>The vein already has its excavator (developer decision: one per vein).</summary>
        VeinHasExcavator = 6,

        /// <summary>The machine already works another vein.</summary>
        EquipmentBusy = 7,

        /// <summary>The machine is out of fuel or broken (STEP 075).</summary>
        EquipmentUnavailable = 8,

        /// <summary>No excavator works this vein (nothing to call back).</summary>
        NotAssigned = 9,
    }
}
