namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Resources the mine stores and moves (STEP 041). Numbers are stored in save files:
    /// never change or reuse a number; only append new kinds at the end.
    /// Amounts are whole numbers in each type's base unit (see <see cref="ResourceUnits"/>).
    /// (자원 종류: 원광석·가공 광석·금·연료. 저장 파일에 숫자로 기록되므로 번호를 바꾸지 않는다)
    /// </summary>
    public enum ResourceType
    {
        None = 0,

        /// <summary>Rock as mined, still carrying its gold (kilograms). Keeps its grade (STEP 050).</summary>
        RawOre = 1,

        /// <summary>Ore broken by the crusher, ready for gold processing (kilograms). Keeps its grade.</summary>
        CrushedOre = 2,

        /// <summary>Recovered gold (milligrams).</summary>
        Gold = 3,

        /// <summary>Diesel for equipment (milliliters).</summary>
        Fuel = 4,
    }
}
