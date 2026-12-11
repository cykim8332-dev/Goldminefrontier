using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Driver seats as <see cref="IWorkerLinks"/> (STEP 072): a dismissed operator leaves its seat through
    /// <see cref="EquipmentOperators.TryRelease"/>, so the machine and its save never keep the old id.
    /// (장비 운전석: 해고하면 운전석에서 내림)
    /// </summary>
    public sealed class EquipmentOperatorLinks : IWorkerLinks
    {
        private readonly EquipmentOperators _operators;
        private readonly EquipmentFleet _fleet;

        public EquipmentOperatorLinks(EquipmentOperators operators, EquipmentFleet fleet)
        {
            _operators = operators ?? throw new ArgumentNullException(nameof(operators));
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
        }

        public string LinkName => "equipment seats";

        public int CountLinks(GameId workerId) => _operators.FindMachineOf(workerId).IsValid ? 1 : 0;

        public int ReleaseLinks(GameId workerId)
        {
            int released = 0;
            GameId machine = _operators.FindMachineOf(workerId);
            while (machine.IsValid && _operators.TryRelease(machine) == OperatorResult.Success)
            {
                released++;
                machine = _operators.FindMachineOf(workerId);
            }
            return released;
        }

        public string DescribeJob(GameId workerId)
        {
            GameId machine = _operators.FindMachineOf(workerId);
            return machine.IsValid && _fleet.TryGet(machine, out EquipmentState e) && e.Model != null ? "Driving " + e.Model.DisplayName : null;
        }
    }
}
