using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Equipment upkeep (STEP 087): every owned machine's card upkeep per day (excavator $40, truck $30), working or parked, billed for
    /// every finished day by the central ledger. (장비 유지비: 보유 장비마다 하루 고정)
    /// </summary>
    public sealed class EquipmentUpkeepSource : IOperatingCostSource
    {
        private readonly EquipmentFleet _fleet;

        public EquipmentUpkeepSource(EquipmentFleet fleet)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
        }

        public OperatingCostKind Kind => OperatingCostKind.Equipment;

        /// <summary>All owned machines' upkeep for one day, dollars.</summary>
        public long CostPerDay
        {
            get
            {
                long total = 0;
                foreach (GameId id in _fleet.EquipmentIds)
                {
                    if (_fleet.TryGet(id, out EquipmentState machine) && machine.Model != null
                        && Money.TryAdd(total, machine.Model.MaintenancePerDay, out long sum))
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
