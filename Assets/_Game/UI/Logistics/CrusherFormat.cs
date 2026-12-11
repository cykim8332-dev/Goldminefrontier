using GoldMineFrontier.Core;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Processing;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the crusher window (STEP 076: hopper, automatic transport requests and their list). English by default (GAME_DESIGN).
    /// (쇄석기 창 글자: 투입구·자동 요청·요청 목록)
    /// </summary>
    public static class CrusherFormat
    {
        public const string Title = "Crusher";
        public const string Status = "Trucks will bring raw ore here";
        public const string OreStorageName = "Ore Storage";
        public const string CrusherName = "Crusher";
        public const string OtherStorageName = "Storage";
        public const string Cancel = "Cancel";

        // STEP 083: the crusher itself.
        public const string Crushing = "Crushing";
        public const string NoOre = "Waiting: no ore";
        public const string OutputFull = "Stopped: output full";
        public const string Off = "Off";

        /// <summary>"Hopper 0.00 / 20.00 t".</summary>
        public static string HopperText(long kilograms, long capacityKilograms) =>
            "Hopper " + ResourceUnits.Format(ResourceType.RawOre, kilograms < 0 ? 0 : kilograms).Replace(" t", "") + " / "
            + ResourceUnits.Format(ResourceType.RawOre, capacityKilograms < 0 ? 0 : capacityKilograms);

        /// <summary>STEP 083: "Output 0.00 / 20.00 t" (crushed ore).</summary>
        public static string OutputText(long kilograms, long capacityKilograms) =>
            "Output " + ResourceUnits.Format(ResourceType.CrushedOre, kilograms < 0 ? 0 : kilograms).Replace(" t", "") + " / "
            + ResourceUnits.Format(ResourceType.CrushedOre, capacityKilograms < 0 ? 0 : capacityKilograms);

        /// <summary>STEP 083: the crusher status line — "Crushing 1.00 t/min", "Waiting: no ore", "Stopped: output full", "Off".</summary>
        public static string StateText(CrusherState state, long kilogramsPerMinute)
        {
            switch (state)
            {
                case CrusherState.Crushing: return Crushing + " " + ResourceUnits.Format(ResourceType.RawOre, kilogramsPerMinute) + "/min";
                case CrusherState.NoOre: return NoOre;
                case CrusherState.OutputFull: return OutputFull;
                default: return Off;
            }
        }

        /// <summary>STEP 083: "Crusher: On" / "Crusher: Off".</summary>
        public static string CrusherSwitchText(bool on) => "Crusher: " + (on ? "On" : "Off");

        /// <summary>"Auto requests: On" / "Auto requests: Off".</summary>
        public static string AutoText(bool enabled) => "Auto requests: " + (enabled ? "On" : "Off");

        /// <summary>"Transport requests (2)" or "No transport requests".</summary>
        public static string RequestsTitle(int count) => count > 0 ? "Transport requests (" + count + ")" : "No transport requests";

        /// <summary>"Raw ore 10.00 t · Ore Storage to Crusher" (the font has no arrow).</summary>
        public static string RequestText(TransportRequest request, GameId oreStorageId, GameId hopperId)
        {
            if (request == null)
            {
                return "";
            }
            return ResourceName(request.Resource) + " " + ResourceUnits.Format(request.Resource, request.Amount) + " · "
                + StorageName(request.FromStorageId, oreStorageId, hopperId) + " to " + StorageName(request.ToStorageId, oreStorageId, hopperId);
        }

        /// <summary>"High" / "Normal" / "Low".</summary>
        /// <summary>STEP 080: a request a truck carries — "Raw ore 10.00 t · In progress · Basic Dump Truck".</summary>
        public static string InProgressText(TransportRequest request, string truckName) =>
            request == null ? "" : ResourceName(request.Resource) + " " + ResourceUnits.Format(request.Resource, request.Amount)
                + " · In progress" + (string.IsNullOrEmpty(truckName) ? "" : " · " + truckName);

        public static string PriorityText(TransportPriority priority)
        {
            switch (priority)
            {
                case TransportPriority.High: return "High";
                case TransportPriority.Low: return "Low";
                default: return "Normal";
            }
        }

        public static string ResourceName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.RawOre: return "Raw ore";
                case ResourceType.CrushedOre: return "Crushed ore";
                case ResourceType.Gold: return "Gold";
                case ResourceType.Fuel: return "Fuel";
                default: return type.ToString();
            }
        }

        private static string StorageName(GameId id, GameId oreStorageId, GameId hopperId)
        {
            if (id == oreStorageId)
            {
                return OreStorageName;
            }
            return id == hopperId ? CrusherName : OtherStorageName;
        }
    }
}
