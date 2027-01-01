using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Finds the crusher's storage (STEP 083): the storage with the crusher's starting-storage name that holds raw ore (its hopper, STEP 076).
    /// Gives it the empty crushed-ore output when it has none (a save from before STEP 083). Ids are looked up each time (they change when
    /// the inventory starts a new game). (쇄석기 저장소 찾기, 예전 저장 파일에 없는 가공 광석 출구 붙이기)
    /// </summary>
    public static class CrusherStorage
    {
        /// <summary>The crusher storage named <paramref name="name"/>, or None.</summary>
        public static GameId Find(Inventory inventory, string name)
        {
            if (inventory == null || string.IsNullOrEmpty(name))
            {
                return GameId.None;
            }
            for (int i = 0; i < inventory.StorageCount; i++)
            {
                GameId id = inventory.StorageIdAt(i);
                if (inventory.GetName(id) == name && inventory.Holds(id, ResourceType.RawOre))
                {
                    return id;
                }
            }
            return GameId.None;
        }

        /// <summary>
        /// Adds the empty crushed-ore output of <paramref name="capacity"/> kg to the crusher storage when it lacks one.
        /// True if one was added.
        /// </summary>
        public static bool EnsureOutput(Inventory inventory, string name, long capacity)
        {
            GameId id = Find(inventory, name);
            if (!id.IsValid || inventory.Holds(id, ResourceType.CrushedOre))
            {
                return false;
            }
            if (!inventory.TryAddEmptyResource(id, ResourceType.CrushedOre, capacity))
            {
                GameLog.Warning("Processing", "Could not add the crushed-ore output to '" + name + "'.");
                return false;
            }
            GameLog.Info("Processing", "Added the missing crushed-ore output to '" + name + "' (save from before STEP 083).");
            return true;
        }
    }
}
