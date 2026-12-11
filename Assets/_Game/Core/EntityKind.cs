namespace GoldMineFrontier.Core
{
    /// <summary>
    /// What an <see cref="GameId"/> points to. Numbers are stored in save files:
    /// never change or reuse an existing number; only append new kinds at the end.
    /// (ID 종류. 저장 파일에 숫자로 기록되므로 기존 번호를 바꾸지 말고 새 종류는 끝에 추가)
    /// </summary>
    public enum EntityKind
    {
        None = 0,
        Worker = 1,
        Equipment = 2,
        OreVein = 3,
        Building = 4,
        Transaction = 5,
        Storage = 6,
        OreBatch = 7,
        Guard = 8,
        Thief = 9,
        Candidate = 10, // STEP 055 hiring candidate (becomes a Worker with a new id when hired)
        TransportRequest = 11, // STEP 076 transport request (logistics)
    }
}
