namespace GoldMineFrontier.UI
{
    /// <summary>
    /// STEP 123-B: how full a store looks (developer decision) — the gold vault and the crusher's hopper and output bars: green
    /// below 80%, yellow from 80%, red when full (a full vault stops the gold plant; a full hopper makes trucks wait; a full output
    /// slows the plant). Whole numbers only, so 79.99% never turns yellow by rounding.
    /// (저장 칸 막대 색: 80% 미만 초록, 80~99% 노랑, 가득 빨강)
    /// </summary>
    public static class StorageFormat
    {
        public const int YellowFromPercent = 80;

        public static UiColorRole Color(long amount, long capacity)
        {
            if (capacity <= 0)
            {
                return UiColorRole.Danger; // no room at all
            }
            if (amount >= capacity)
            {
                return UiColorRole.Danger;
            }
            return amount * 100 >= capacity * YellowFromPercent ? UiColorRole.Gold : UiColorRole.Money;
        }
    }
}
