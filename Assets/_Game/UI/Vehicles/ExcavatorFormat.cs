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
                return None;
            }
            switch (state)
            {
                case EquipmentWorkState.Working:
                    return "Digging " + ResourceUnits.Format(ResourceType.RawOre, kilogramsPerHour).Replace(" t", " t/h");
                case EquipmentWorkState.OutOfFuel:
                    return "Out of fuel";
                case EquipmentWorkState.Broken:
                    return "Broken";
                default:
                    return "On the way";
            }
        }

        /// <summary>Why "Send" is not possible, for the vein window's result line (null when it is).</summary>
        public static string RefusalText(EquipmentJobResult result)
        {
            switch (result)
            {
                case EquipmentJobResult.Success:
                    return null;
                case EquipmentJobResult.NoFreeExcavator:
                    return "No free excavator — buy one in the Shop.";
                case EquipmentJobResult.VeinDepleted:
                    return "This vein is depleted.";
                case EquipmentJobResult.VeinHasExcavator:
                    return "This vein already has an excavator.";
                default:
                    return "Cannot send an excavator (" + result + ").";
            }
        }
    }
}
