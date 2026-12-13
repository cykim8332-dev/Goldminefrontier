using GoldMineFrontier.Core;

namespace GoldMineFrontier.Construction
{
    /// <summary>What takes up one grid cell and whose it is (a building or vein id; None for roads, parking and the like). (칸 점유 정보)</summary>
    public readonly struct CellOccupant
    {
        public static readonly CellOccupant Free = new CellOccupant(CellUse.Free, GameId.None);

        public CellOccupant(CellUse use, GameId owner)
        {
            Use = use;
            Owner = owner;
        }

        public CellUse Use { get; }

        public GameId Owner { get; }

        public bool IsFree => Use == CellUse.Free;

        public override string ToString() => Owner.IsValid ? Use + " " + Owner : Use.ToString();
    }
}
