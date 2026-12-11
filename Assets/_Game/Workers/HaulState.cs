namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Where a truck on auto haul stands (STEP 080, the plan's states: waiting, to the loading spot, loading, to the crusher, unloading,
    /// back, job cancelled, broken). Changes only through <see cref="TruckHauling"/>'s state machine.
    /// (자동 운송 트럭 상태: 대기·적재장 이동·적재·쇄석기 이동·하역·복귀·작업 취소·고장·연료 없음)
    /// </summary>
    public enum HaulState
    {
        /// <summary>Auto haul is off and no trip is running.</summary>
        Off = 0,

        /// <summary>Auto haul is on; no request to take (or no operator at the wheel yet) — it waits where it is parked.</summary>
        WaitingForWork = 1,

        /// <summary>Took a request and drives to the loading spot (or waits in line there).</summary>
        ToLoading = 2,

        /// <summary>Being loaded at the loading spot.</summary>
        Loading = 3,

        /// <summary>Drives its load to the unloading spot at the crusher (or waits in line there).</summary>
        ToUnloading = 4,

        /// <summary>Being unloaded into the crusher hopper (waits there while the hopper is full).</summary>
        Unloading = 5,

        /// <summary>Delivered: drives back to the parking area.</summary>
        Returning = 6,

        /// <summary>Its request was cancelled before loading: drives back to the parking area.</summary>
        Cancelled = 7,

        /// <summary>Broke down where it is (its request went back to the list).</summary>
        Broken = 8,

        /// <summary>Ran out of fuel where it is (its request went back to the list).</summary>
        OutOfFuel = 9,
    }
}
