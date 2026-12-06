namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A game object's state changed (worker started mining, truck broke down, building finished...).
    /// Listeners look up the details by <see cref="EntityId"/>; the event only says what changed.
    /// (개체 상태 변경 알림: 누가, 무엇이, 어떻게 바뀌었는지)
    /// </summary>
    public readonly struct EntityStateChangedEvent : IGameEvent
    {
        public EntityStateChangedEvent(GameId entityId, string change, string oldValue, string newValue)
        {
            EntityId = entityId;
            Change = change;
            OldValue = oldValue;
            NewValue = newValue;
        }

        /// <summary>The changed object.</summary>
        public GameId EntityId { get; }

        /// <summary>What changed, "module.field" style (e.g. "workers.state", "vehicles.durability").</summary>
        public string Change { get; }

        /// <summary>Value before the change, as text for logs and UI (may be null).</summary>
        public string OldValue { get; }

        /// <summary>Value after the change, as text for logs and UI (may be null).</summary>
        public string NewValue { get; }

        public override string ToString() => EntityId + " " + Change + ": " + OldValue + " -> " + NewValue;
    }
}
