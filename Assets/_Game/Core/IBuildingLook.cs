namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A part that only belongs to the look of a building (a moving door, a chimney). Newly built buildings are copies without the working
    /// parts of the original; parts with this marker stay on the copy (STEP 113).
    /// (건물의 겉모습에만 쓰이는 부품 표시 — 새로 지은 건물에도 남는다)
    /// </summary>
    public interface IBuildingLook
    {
    }
}
