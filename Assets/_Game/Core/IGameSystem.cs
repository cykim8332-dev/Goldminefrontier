namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A game-wide system started by <see cref="GameBootstrap"/> in a fixed order.
    /// (게임 시작 시 정해진 순서로 켜지는 시스템이 지켜야 할 약속)
    /// </summary>
    public interface IGameSystem
    {
        /// <summary>Readable name used in logs and error messages.</summary>
        string SystemName { get; }

        /// <summary>
        /// Start order. Lower numbers start first and shut down last.
        /// Use the constants in <see cref="SystemInitOrder"/>. Two systems may not share a number.
        /// </summary>
        int InitOrder { get; }

        /// <summary>Called once at game start. Throw an exception if the system cannot work.</summary>
        void Initialize();

        /// <summary>Called once when the game ends, in reverse start order.</summary>
        void Shutdown();
    }
}
