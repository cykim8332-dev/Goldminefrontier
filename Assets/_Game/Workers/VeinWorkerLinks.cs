using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Worker places on ore veins as <see cref="IWorkerLinks"/> (STEP 059): a dismissed worker is taken off its vein through
    /// <see cref="OreVeins.TryRemoveWorker"/>, so the vein's worker count and save never keep the old id.
    /// (광맥 작업 자리: 해고하면 광맥에서 빠짐)
    /// </summary>
    public sealed class VeinWorkerLinks : IWorkerLinks
    {
        private readonly OreVeins _veins;

        public VeinWorkerLinks(OreVeins veins)
        {
            _veins = veins ?? throw new ArgumentNullException(nameof(veins));
        }

        public string LinkName => "veins";

        public int CountLinks(GameId workerId)
        {
            int count = 0;
            foreach (GameId veinId in _veins.VeinIds)
            {
                if (_veins.TryGet(veinId, out OreVeinState vein) && vein.HasWorker(workerId))
                {
                    count++;
                }
            }
            return count;
        }

        public int ReleaseLinks(GameId workerId)
        {
            int released = 0;
            // A worker is on at most one vein, but loop until none is left in case a broken save put it on two.
            GameId veinId = _veins.FindVeinOf(workerId);
            while (veinId.IsValid && _veins.TryRemoveWorker(veinId, workerId) == VeinResult.Success)
            {
                released++;
                veinId = _veins.FindVeinOf(workerId);
            }
            return released;
        }

        public string DescribeJob(GameId workerId)
        {
            GameId veinId = _veins.FindVeinOf(workerId);
            return veinId.IsValid && _veins.TryGet(veinId, out OreVeinState vein) ? "Mining " + vein.DisplayName : null;
        }
    }
}
