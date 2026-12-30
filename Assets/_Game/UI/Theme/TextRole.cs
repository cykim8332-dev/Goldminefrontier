namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Size and font step of a text (STEP 120, UI_GUIDE.md 3): titles, headings, numbers and button labels use the narrow bold
    /// font (Oswald), body and small text the reading font (Noto Sans KR, which also has Korean).
    /// (글자 단계: 제목·소제목·숫자·버튼 글자는 Oswald, 본문·작은 글씨는 Noto Sans KR)
    /// </summary>
    public enum TextRole
    {
        Title,
        Heading,
        Body,
        Small,
        Number,
        ButtonLabel
    }
}
