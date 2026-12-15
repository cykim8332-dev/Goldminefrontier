namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Which side a combat character is on (STEP 098). Numbers will be stored in save files:
    /// never change or reuse a number; only append new sides at the end.
    /// (전투 진영: 아군·적군. 저장 파일에 숫자로 기록되므로 번호를 바꾸지 않는다)
    /// </summary>
    public enum CombatFaction
    {
        None = 0,
        Ally = 1,  // the player's guards
        Enemy = 2, // thieves
    }
}
