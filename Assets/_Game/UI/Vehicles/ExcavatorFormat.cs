using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the excavator line in the vein window (STEP 071). English by default (GAME_DESIGN), amounts rounded down.
    /// (광맥 창 굴착기 줄의 글자: 상태·속도, Send/Recall 버튼)
    /// </summary>
    public static class ExcavatorFormat
    {
        public const string Label = "Excavator";
        public const string None = "None";
        public const string Send = "Send";
        public const string Recall = "Recall";

        /// <summary>
        /// Status of the vein's excavator: "None", "On the way", "Digging 1.60 t/h" (kg/h shown in tonnes), or the machine state
        /// when it cannot work.
        /// </summary>
        public static string StatusText(bool hasExcavator, EquipmentWorkState state, long kilogramsPerHour)
        {
            if (!hasExcavator)
            {
                return Loc.T(None);
            }
            switch (state)
            {
                case EquipmentWorkState.Working:
                    return Loc.F("Digging {0}", ResourceUnits.Format(ResourceType.RawOre, kilogramsPerHour).Replace(" t", " t/h"));
                case EquipmentWorkState.OutOfFuel:
                    return Loc.T("Out of fuel");
                case EquipmentWorkState.Broken:
                    return Loc.T("Broken");
                default:
                    return Loc.T("On the way");
            }
        }

        public const string NeedsOperator = "Needs operator";
        public const string OperatorWalking = "Operator walking";
        public const string OperatorResting = "Operator resting";

        /// <summary>
        /// STEP 072: the status with its operator (developer decision: a machine works only with its operator aboard and Driving) —
        /// "Needs operator" with no operator, "Operator walking" until it gets in, "Operator resting" while it rests inside; broken or
        /// out of fuel wins; otherwise as <see cref="StatusText(bool, EquipmentWorkState, long)"/>.
        /// </summary>
        public static string StatusText(bool hasExcavator, EquipmentWorkState state, long kilogramsPerHour, bool hasOperator, bool operatorAboard,
            MinerActivity operatorActivity)
        {
            if (!hasExcavator || state == EquipmentWorkState.Broken || state == EquipmentWorkState.OutOfFuel)
            {
                return StatusText(hasExcavator, state, kilogramsPerHour);
            }
            if (!hasOperator)
            {
                return Loc.T(NeedsOperator);
            }
            if (!operatorAboard)
            {
                return Loc.T(OperatorWalking);
            }
            if (operatorActivity == MinerActivity.Resting)
            {
                return Loc.T(OperatorResting);
            }
            return StatusText(true, state, kilogramsPerHour);
        }

        /// <summary>Why "Send" is not possible, for the vein window's result line (null when it is).</summary>
        public static string RefusalText(EquipmentJobResult result)
        {
            switch (result)
            {
                case EquipmentJobResult.Success:
                    return null;
                case EquipmentJobResult.NoFreeExcavator:
                    return Loc.T("No free excavator — buy one in the Shop.");
                case EquipmentJobResult.VeinDepleted:
                    return Loc.T("This vein is depleted.");
                case EquipmentJobResult.VeinHasExcavator:
                    return Loc.T("This vein already has an excavator.");
                default:
                    return Loc.F("Cannot send an excavator ({0}).", result);
            }
        }
    }
}
