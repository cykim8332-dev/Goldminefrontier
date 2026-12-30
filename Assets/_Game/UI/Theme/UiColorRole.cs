namespace GoldMineFrontier.UI
{
    /// <summary>
    /// What a colour is for (STEP 120, UI_GUIDE.md 2). Screens name the role; <see cref="UiTheme"/> holds the colour.
    /// (색의 쓰임: 패널·머리줄·강조·금·돈·위험·보조·글자·흐린 글자·버튼 위 어두운 글자)
    /// </summary>
    public enum UiColorRole
    {
        Panel,
        PanelHeader,
        Accent,
        Gold,
        Money,
        Danger,
        Secondary,
        Text,
        TextMuted,
        TextOnAccent
    }
}
