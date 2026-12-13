using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Published once at game midnight after the day's operating costs were billed (STEP 087), when anything was due or owed.
    /// Equipment + Building + Power is what was billed for the finished day; Paid is what left the wallet (owed costs from before
    /// first); Owed is what is still unpaid afterwards. (자정 운영비 청구 결과)
    /// </summary>
    public readonly struct OperatingCostsPaidEvent : IGameEvent
    {
        public OperatingCostsPaidEvent(int day, long equipment, long building, long power, long paid, long owed)
        {
            Day = day;
            Equipment = equipment;
            Building = building;
            Power = power;
            Paid = paid;
            Owed = owed;
        }

        /// <summary>The finished day that was billed.</summary>
        public int Day { get; }

        public long Equipment { get; }

        public long Building { get; }

        public long Power { get; }

        /// <summary>Equipment + Building + Power.</summary>
        public long Total => Equipment + Building + Power;

        /// <summary>Dollars paid now (old owed costs first, then today's).</summary>
        public long Paid { get; }

        /// <summary>Dollars still owed after paying.</summary>
        public long Owed { get; }
    }
}
