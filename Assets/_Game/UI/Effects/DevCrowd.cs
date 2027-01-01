using System.Collections;
using System.Text;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// STEP 130 measuring tool, development builds and the editor only: fills the mine with the most the game allows — money in, every
    /// machine the shop sells (2 excavators, 4 trucks) with a driver each, miners for the rest of the places on the veins, every guard —
    /// through the game's own hire, buy and assign steps, so the rules stay the same. With <c>workers</c> above the rules card's limit it
    /// first raises the limit in memory only (<see cref="WorkerHiring.DevSetMaxWorkers"/>); the extra miners wait at the rest area when the
    /// veins are full. <see cref="Raid"/> starts a raid (thieves an hour later). The save on the device changes like in a normal game:
    /// back it up first and put it back after. (개발용: 최대 인원 채우기 — 실제 규칙 그대로)
    /// </summary>
    public sealed class DevCrowd : MonoBehaviour
    {
        /// <summary>Money put in first so every hire and purchase can be paid.</summary>
        public const long Money = 5_000_000;

        private const string LogCategory = "Perf";

        /// <summary>What the last fill did (one line per part), or null while it runs.</summary>
        public static string LastReport { get; private set; }

        /// <summary>True while a fill is running.</summary>
        public static bool Running { get; private set; }

        private int _workers;
        private bool _buildings;

        /// <summary>Placement checks tried per frame while filling with buildings (the scan is spread over frames).</summary>
        public const int ChecksPerFrame = 200;

        /// <summary>Starts filling the mine; <paramref name="workers"/> is the total workers wanted (0 = the rules card's limit). False when refused.</summary>
        public static bool Fill(int workers)
        {
            if (!Debug.isDebugBuild || Running || WorkerSystem.Current == null || VehicleSystem.Current == null || EconomySystem.Current == null)
            {
                return false;
            }
            var go = new GameObject("DevCrowd");
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<DevCrowd>()._workers = workers;
            Running = true;
            LastReport = null;
            return true;
        }

        /// <summary>
        /// STEP 131: fills every free place with buildings through the game's own placement check and build (paid, road access kept):
        /// every cell and turn with the kinds taking turns, again and again until a whole pass places nothing. False when refused.
        /// </summary>
        public static bool Build()
        {
            if (!Debug.isDebugBuild || Running || ConstructionSystem.Current == null || ConstructionSystem.Current.Grid == null
                || EconomySystem.Current == null)
            {
                return false;
            }
            var go = new GameObject("DevCrowd");
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<DevCrowd>()._buildings = true;
            Running = true;
            LastReport = null;
            return true;
        }

        /// <summary>STEP 131: thieves come in from the map edge until the spawner's limit (development only). How many came.</summary>
        public static int Thieves()
        {
            ThiefSpawner spawner = FindFirstObjectByType<ThiefSpawner>();
            int made = 0;
            while (Debug.isDebugBuild && spawner != null && spawner.CanSpawn && spawner.TrySpawn(out _))
            {
                made++;
            }
            return made;
        }

        /// <summary>Starts a raid now (development only). False when one is on already.</summary>
        public static bool Raid()
        {
            RaidDirector director = FindFirstObjectByType<RaidDirector>();
            return Debug.isDebugBuild && director != null && director.StartNow();
        }

        private IEnumerator Start()
        {
            var b = new StringBuilder();
            try
            {
                yield return _buildings ? RunBuildings(b) : Run(b);
            }
            finally
            {
                LastReport = b.ToString();
                Running = false;
                Debug.Log("[" + LogCategory + "] crowd: " + LastReport.Replace('\n', ' '));
                Destroy(gameObject);
            }
        }

        private IEnumerator Run(StringBuilder b)
        {
            WorkerSystem workers = WorkerSystem.Current;
            EquipmentPurchase shop = VehicleSystem.Current.Purchase;
            EconomySystem.Current.TryEarn(Money, "dev.crowd", out _);

            if (_workers > workers.Hiring.MaxWorkers)
            {
                b.Append("worker limit ").Append(workers.Hiring.MaxWorkers).Append(" -> ").Append(_workers)
                    .Append(workers.Hiring.DevSetMaxWorkers(_workers) ? "" : " refused").Append('\n');
            }

            // every machine the shop still sells
            var machines = new System.Collections.Generic.List<GameId>();
            foreach (string model in new[] { "equipment.excavator_basic", "equipment.dump_truck_basic" })
            {
                while (shop.TryBuy(model, out GameId id) == BuyResult.Success)
                {
                    machines.Add(id);
                }
            }
            yield return null;
            yield return null;

            // a driver for each machine without one
            int drivers = 0;
            foreach (GameId machine in machines)
            {
                if (!Hire(workers, out GameId driver))
                {
                    break;
                }
                yield return null;
                if (workers.Operators.TryAssign(machine, driver) == OperatorResult.Success)
                {
                    drivers++;
                }
            }
            yield return null;
            yield return null;

            // excavators to the veins, trucks on auto haul
            int dug = 0, hauling = 0;
            foreach (GameId machine in machines)
            {
                if (workers.EquipmentJobs.IsExcavator(machine))
                {
                    foreach (GameId vein in MiningSystem.Current.Veins.VeinIds)
                    {
                        if (workers.EquipmentJobs.TrySend(vein, machine) == EquipmentJobResult.Success)
                        {
                            dug++;
                            break;
                        }
                    }
                }
                else if (workers.TruckHauling.TrySetAuto(machine, true))
                {
                    hauling++;
                }
            }

            // miners for the rest, onto any vein with a free place
            int miners = 0, placed = 0;
            while (workers.Hiring.HasFreePlace && Hire(workers, out GameId miner))
            {
                miners++;
                yield return null;
                foreach (GameId vein in MiningSystem.Current.Veins.VeinIds)
                {
                    if (workers.Jobs.TryAssign(miner, vein) == AssignResult.Success)
                    {
                        placed++;
                        break;
                    }
                }
            }

            int guards = 0;
            GuardHiring guardHiring = GuardSystem.Current != null ? GuardSystem.Current.Hiring : null;
            while (guardHiring != null && guardHiring.TryHire(out _) == GuardResult.Success)
            {
                guards++;
            }

            b.Append("machines ").Append(machines.Count).Append(" (drivers ").Append(drivers).Append(", excavators digging ").Append(dug)
                .Append(", trucks hauling ").Append(hauling).Append(")\n");
            b.Append("miners ").Append(miners).Append(" (on veins ").Append(placed).Append(")\n");
            b.Append("workers ").Append(workers.Roster.Count).Append(" of ").Append(workers.Hiring.MaxWorkers).Append('\n');
            b.Append("guards ").Append(guardHiring != null ? guardHiring.Count : 0).Append(" (new ").Append(guards).Append(")");
        }

        private IEnumerator RunBuildings(StringBuilder b)
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            EconomySystem.Current.TryEarn(Money, "dev.crowd", out _);
            int before = construction.Buildings.Count;
            int checks = 0;
            int next = 0; // the kinds take turns, so the mine gets a mix like a real one
            bool placed = true;
            while (placed)
            {
                placed = false;
                BuildGrid grid = construction.Grid;
                for (int x = grid.MinCell.x; x <= grid.MaxCell.x; x++)
                {
                    for (int y = grid.MinCell.y; y <= grid.MaxCell.y; y++)
                    {
                        for (int r = 0; r < 4; r++)
                        {
                            var origin = new Vector2Int(x, y);
                            var turn = (BuildingRotation)r;
                            for (int k = 0; k < construction.CardList.Count; k++)
                            {
                                BuildingDefinition card = construction.CardList[(next + k) % construction.CardList.Count];
                                if (++checks % ChecksPerFrame == 0)
                                {
                                    yield return null;
                                }
                                if (construction.CheckPlacement(card, origin, turn).IsOk
                                    && construction.TryBuild(card, origin, turn, out _, out _) == BuildResult.Success)
                                {
                                    placed = true;
                                    next = (next + k + 1) % construction.CardList.Count;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            b.Append("buildings ").Append(before).Append(" -> ").Append(construction.Buildings.Count).Append(" (checks ").Append(checks).Append(")");
        }

        // Hires the first candidate; a new list is made when the list is empty (the crowd test needs more than one day's list).
        private static bool Hire(WorkerSystem workers, out GameId workerId)
        {
            workerId = GameId.None;
            if (!workers.Hiring.HasFreePlace)
            {
                return false;
            }
            if (workers.Market.Count == 0)
            {
                workers.Market.OnDayStarted(workers.Market.NextRefreshDay);
            }
            return workers.Market.Count > 0 && workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out workerId) == HireResult.Success;
        }
    }
}
