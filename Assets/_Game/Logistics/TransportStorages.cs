using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Finds the storages of the STEP 076 transport route (developer decision: ore storage → crusher). The crusher hopper is the
    /// storage with the crusher's starting-storage name that holds raw ore; the source is the first other storage holding raw ore that
    /// is not a machine's own storage. Ids are looked up each time (they change when the inventory starts a new game).
    /// (운송 구간 저장소 찾기: 쇄석기 투입구와 광석 저장소, 예전 저장 파일에 없는 투입구 만들기)
    /// </summary>
    public static class TransportStorages
    {
        /// <summary>The crusher hopper named <paramref name="hopperName"/>, or None.</summary>
        public static GameId FindHopper(Inventory inventory, string hopperName)
        {
            if (inventory == null || string.IsNullOrEmpty(hopperName))
            {
                return GameId.None;
            }
            for (int i = 0; i < inventory.StorageCount; i++)
            {
                GameId id = inventory.StorageIdAt(i);
                if (inventory.GetName(id) == hopperName && inventory.Holds(id, ResourceType.RawOre))
                {
                    return id;
                }
            }
            return GameId.None;
        }

        /// <summary>The ore storage: the first storage holding raw ore that is neither the hopper nor a machine storage, or None.</summary>
        public static GameId FindOreSource(Inventory inventory, GameId hopperId, Func<GameId, bool> isMachineStorage)
        {
            if (inventory == null)
            {
                return GameId.None;
            }
            for (int i = 0; i < inventory.StorageCount; i++)
            {
                GameId id = inventory.StorageIdAt(i);
                if (id != hopperId && inventory.Holds(id, ResourceType.RawOre) && (isMachineStorage == null || !isMachineStorage(id)))
                {
                    return id;
                }
            }
            return GameId.None;
        }

        /// <summary>
        /// Makes the empty hopper from <paramref name="setup"/> when the inventory has none (an old save from before STEP 076).
        /// Returns the hopper id (None when it could not be made).
        /// </summary>
        public static GameId EnsureHopper(Inventory inventory, StorageSetup setup)
        {
            if (inventory == null || setup == null)
            {
                return GameId.None;
            }
            GameId found = FindHopper(inventory, setup.Name);
            if (found.IsValid)
            {
                return found;
            }
            var empty = new StorageSetup(setup.Name);
            foreach (ResourceType type in setup.Resources)
            {
                empty.Holds(type, setup.CapacityOf(type));
            }
            if (!inventory.TryCreateStorage(empty, out GameId id))
            {
                GameLog.Warning("Logistics", "Could not add the missing storage '" + setup.Name + "'.");
                return GameId.None;
            }
            GameLog.Info("Logistics", "Added the missing storage '" + setup.Name + "' (save from before STEP 076).");
            return id;
        }
    }
}
