using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The answer of the placement check (STEP 093): the result and what it is about — the cell and what takes it (outside, taken,
    /// entrance), the building whose way would be cut, or how much money is missing. (설치 검사 답: 결과와 이유의 자세한 내용)
    /// </summary>
    public readonly struct PlacementCheck
    {
        public PlacementCheck(PlacementResult result, Vector2Int cell = default, CellOccupant blocker = default,
            BuildingState blockedBuilding = null, long shortfall = 0)
        {
            Result = result;
            Cell = cell;
            Blocker = blocker;
            BlockedBuilding = blockedBuilding;
            Shortfall = shortfall;
        }

        public static PlacementCheck Ok => new PlacementCheck(PlacementResult.Ok);

        public PlacementResult Result { get; }

        /// <summary>The cell the answer is about (the first taken cell, or the entrance cell).</summary>
        public Vector2Int Cell { get; }

        /// <summary>What takes <see cref="Cell"/> (OutOfBounds outside the mine); Free when not about a cell.</summary>
        public CellOccupant Blocker { get; }

        /// <summary>The building whose way to the road would be cut (BlocksEntrance), or null.</summary>
        public BuildingState BlockedBuilding { get; }

        /// <summary>Money missing (NotEnoughMoney), else 0.</summary>
        public long Shortfall { get; }

        public bool IsOk => Result == PlacementResult.Ok;

        public override string ToString()
        {
            switch (Result)
            {
                case PlacementResult.Ok: return "can be placed";
                case PlacementResult.OutOfBounds:
                case PlacementResult.Blocked: return "blocked by " + Blocker + " at " + Cell;
                case PlacementResult.EntranceBlocked: return "entrance " + Cell + " blocked by " + Blocker;
                case PlacementResult.NoRoadAccess: return "no way from the entrance " + Cell + " to the road";
                case PlacementResult.BlocksEntrance: return "cuts the way of " + (BlockedBuilding != null ? BlockedBuilding.ToString() : "a building");
                case PlacementResult.NotEnoughMoney: return "needs $" + Shortfall + " more";
                default: return Result.ToString();
            }
        }
    }
}
