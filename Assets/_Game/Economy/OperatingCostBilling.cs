using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Bills the day's operating costs at game midnight (STEP 087). It starts after the workers (InitOrder DependentDomains + 50) so it
    /// hears the midnight event after the payroll: wages are paid first, then <see cref="OperatingCosts.OnDayStarted"/>. Put it on a
    /// child of GameBootstrap next to the EconomySystem.
    /// (자정 운영비 청구: 급여 다음에 장부에 청구를 맡김)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OperatingCostBilling : MonoBehaviour, IGameSystem
    {
        private EventBus _events;

        public string SystemName => "OperatingCostBilling";

        public int InitOrder => SystemInitOrder.DependentDomains + 50;

        public void Initialize()
        {
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameDayStartedEvent>(OnDayStarted);
            GameLog.Info("Economy", "Operating costs billed at midnight (" + (EconomySystem.Current?.OperatingCosts?.SourceCount ?? 0)
                + " cost sources).", this);
        }

        public void Shutdown()
        {
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events = null;
        }

        private static void OnDayStarted(GameDayStartedEvent e)
        {
            EconomySystem.Current?.OperatingCosts?.OnDayStarted(e.Day);
        }
    }
}
