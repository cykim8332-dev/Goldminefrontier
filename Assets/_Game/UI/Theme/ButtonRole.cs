namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The four kinds of button (STEP 120, UI_GUIDE.md 4): the main action (yellow), a dangerous action that loses something
    /// (red — fire, demolish), a side action (grey) and the close button (grey with the close icon).
    /// (버튼 4종: 주 버튼 노랑·위험 버튼 빨강·보조 버튼 회색·닫기)
    /// </summary>
    public enum ButtonRole
    {
        Primary,
        Danger,
        Secondary,
        Close
    }
}
