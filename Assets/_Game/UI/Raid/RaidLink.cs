using GoldMineFrontier.Construction;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Hands the raid what only the upper layer can see (STEP 106): each gold vault's upgrade level (a reinforced vault makes stealing
    /// longer) and the guard zone thieves never come in from. Raid cannot see Construction or Workers, so this sits in UI.
    /// (습격에 필요한 정보 연결: 금 창고 업그레이드 단계·경비 구역)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaidLink : MonoBehaviour
    {
        [SerializeField] private ThiefSpawner _spawner;
        [SerializeField] private GuardSpawner _guards;

        private void LateUpdate() => Sync();

        /// <summary>Copies the levels and the zone now (public for tests).</summary>
        public void Sync()
        {
            if (_spawner == null)
            {
                _spawner = FindAnyObjectByType<ThiefSpawner>();
            }
            if (_guards == null)
            {
                _guards = FindAnyObjectByType<GuardSpawner>();
            }
            if (_spawner != null)
            {
                if (_guards != null)
                {
                    _spawner.SetSafeZone(_guards.ZoneCenter, _guards.ZoneRadius);
                }
                else
                {
                    _spawner.SetSafeZone(Vector3.zero, 0f);
                }
            }
            ConstructionSystem construction = ConstructionSystem.Current;
            for (int nTarget = 0; nTarget < RaidTarget.All.Count; nTarget++)
            {
                RaidTarget target = RaidTarget.All[nTarget];
                PlacedBuilding building = target.GetComponent<PlacedBuilding>();
                int level = 0;
                if (building != null && construction != null && construction.Buildings != null
                    && construction.Buildings.TryGet(building.Id, out BuildingState state))
                {
                    level = state.UpgradeLevel;
                }
                if (target.UpgradeLevel != level)
                {
                    target.SetUpgradeLevel(level);
                }
            }
        }
    }
}
