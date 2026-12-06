namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Marker for messages sent through <see cref="EventBus"/>. Make events small readonly structs
    /// that describe what already happened (past tense: MoneyChangedEvent), never commands.
    /// The module that owns the data defines its events (Economy defines MoneyChangedEvent).
    /// (이벤트 메시지 표시용 약속. "이미 일어난 일"만 알린다)
    /// </summary>
    public interface IGameEvent
    {
    }
}
