using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Building operating costs (STEP 087): each building's card cost per day (gold vault, ore storage, fuel tank, crusher), billed for
    /// every finished day. (시설 운영비: 건물 카드의 하루 운영비 합계)
    /// </summary>
    public sealed class BuildingCostSource : IOperatingCostSource
    {
        private readonly Func<IEnumerable<BuildingDefinition>> _buildings;

        public BuildingCostSource(Func<IEnumerable<BuildingDefinition>> buildings)
        {
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
        }

        public OperatingCostKind Kind => OperatingCostKind.Building;

        /// <summary>
        /// STEP 090: the cards of the buildings standing in the mine, one per building (set by the construction system, which keeps the
        /// building list). Empty = the cards given to the constructor (the starting storages).
        /// </summary>
        public Func<IEnumerable<BuildingDefinition>> Buildings { get; set; }

        /// <summary>All buildings' operating cost for one day, dollars.</summary>
        public long CostPerDay
        {
            get
            {
                long total = 0;
                foreach (BuildingDefinition building in (Buildings ?? _buildings)())
                {
                    if (building != null && Money.TryAdd(total, building.OperatingCostPerDay, out long sum))
                    {
                        total = sum;
                    }
                }
                return total;
            }
        }

        public long TakeDueCost(int days) =>
            days > 0 && Money.TryMultiply(CostPerDay, days, out long due) ? due : 0;
    }
}
