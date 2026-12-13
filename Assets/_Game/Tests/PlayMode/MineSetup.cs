using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Stats;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 089 helpers for whole-mine scene tests: a fresh game, hiring the best candidate for a job, and putting miners, excavators
    /// and trucks to work the way a player does (a truck on Auto haul with its driver).
    /// (전체 광산 테스트 도우미: 새 게임, 채용, 광부·굴착기·트럭 배치)
    /// </summary>
    public static class MineSetup
    {
        public const string Excavator = "equipment.excavator_basic";
        public const string Truck = "equipment.dump_truck_basic";

        public static void ResetGame()
        {
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.ResetToNewGame();
            ProcessingSystem.Current?.GoldPlant?.ResetToNewGame();
            ProcessingSystem.Current?.Power?.ResetToNewGame();
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            LogisticsSystem.Current?.Hauls?.ResetToNewGame();
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll?.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            WorkerSystem.Current?.TruckHauling?.Reset();
            WorkerSystem.Current?.Traffic?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            EconomySystem.Current?.OperatingCosts?.ResetToNewGame();
            StatsSystem.Current?.Book?.ResetToNewGame();
            Construction.ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            StatsSystem.Current?.Bottlenecks.Clear();
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
        }

        public static GameId VeinB => MiningSystem.Current.Veins.FindBySite("test_b");

        public static GameId VeinA => MiningSystem.Current.Veins.FindBySite("test_a");

        /// <summary>Hires the candidate with the most technique (machines) or strength (pick and shovel).</summary>
        public static GameId Hire(bool forMachines)
        {
            WorkerSystem workers = WorkerSystem.Current;
            WorkerCandidate best = null;
            foreach (WorkerCandidate c in workers.Market.Candidates)
            {
                int score = forMachines ? c.Stats.Technique : c.Stats.Strength;
                int bestScore = best == null ? -1 : forMachines ? best.Stats.Technique : best.Stats.Strength;
                if (score > bestScore)
                {
                    best = c;
                }
            }
            Assert.IsNotNull(best, "a candidate to hire");
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(best.Id, out GameId worker));
            return worker;
        }

        /// <summary>A miner digging <paramref name="vein"/> by hand.</summary>
        public static GameId Miner(GameId vein)
        {
            GameId worker = Hire(false);
            Assert.AreEqual(AssignResult.Success, WorkerSystem.Current.Jobs.TryAssign(worker, vein));
            return worker;
        }

        /// <summary>An excavator sent to <paramref name="vein"/> with a driver.</summary>
        public static IEnumerator ExcavatorAt(GameId vein)
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy(Excavator, out GameId machine));
            GameId driver = Hire(true);
            yield return null;
            Assert.AreEqual(EquipmentJobResult.Success, WorkerSystem.Current.EquipmentJobs.TrySend(vein, machine));
            Assert.AreEqual(OperatorResult.Success, WorkerSystem.Current.Operators.TryAssign(machine, driver));
        }

        /// <summary>A truck on Auto haul with a driver.</summary>
        public static IEnumerator HaulingTruck()
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy(Truck, out GameId truck));
            GameId driver = Hire(true);
            yield return null;
            Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(truck, true));
            Assert.AreEqual(OperatorResult.Success, WorkerSystem.Current.Operators.TryAssign(truck, driver));
        }

        /// <summary>Raw ore anywhere in the mine: storages, truck beds and the crusher hopper, kg.</summary>
        public static long RawOreEverywhere()
        {
            Inventory stock = InventorySystem.Current.Inventory;
            long total = 0;
            foreach (GameId id in stock.StorageIds)
            {
                total += stock.GetAmount(id, ResourceType.RawOre);
            }
            return total;
        }

        /// <summary>Crushed ore anywhere in the mine (the crusher output), kg.</summary>
        public static long CrushedOreEverywhere()
        {
            Inventory stock = InventorySystem.Current.Inventory;
            long total = 0;
            foreach (GameId id in stock.StorageIds)
            {
                total += stock.GetAmount(id, ResourceType.CrushedOre);
            }
            return total;
        }

        public static long VaultGold()
        {
            GameId vault = InventorySystem.Current.FindStorageFor(ResourceType.Gold);
            return InventorySystem.Current.Inventory.GetAmount(vault, ResourceType.Gold);
        }
    }
}
