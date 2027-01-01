using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 130 crowd tool in the real scene: filling the mine goes through the game's own rules — every worker place, machines until
    /// the shop refuses, every guard — and the worker limit stays the rules card's unless a bigger crowd is asked for, which raises it
    /// in memory only. (개발용 최대 인원 채우기: 실제 규칙 그대로, 한도는 요청할 때만 메모리에서)
    /// </summary>
    public class DevCrowdSceneTests
    {
        private int _cardLimit;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            MineSetup.ResetGame();
            yield return null;
            _cardLimit = WorkerSystem.Current.Hiring.MaxWorkers;
        }

        [TearDown]
        public void TearDown()
        {
            MineSetup.ResetGame();
            WorkerSystem.Current?.Hiring?.DevSetMaxWorkers(_cardLimit);
        }

        private static IEnumerator WaitForFill()
        {
            float end = Time.realtimeSinceStartup + 30f;
            while (DevCrowd.Running && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            Assert.IsFalse(DevCrowd.Running, "the fill finished");
            Assert.IsNotNull(DevCrowd.LastReport);
        }

        [UnityTest]
        public IEnumerator Fill_TheGamesMost_ByTheRules()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.IsTrue(DevCrowd.Fill(0));
            Assert.IsFalse(DevCrowd.Fill(0), "one fill at a time");
            yield return WaitForFill();

            Assert.AreEqual(_cardLimit, workers.Hiring.MaxWorkers, "the limit is the rules card's");
            Assert.AreEqual(_cardLimit, workers.Roster.Count, "every worker place is taken");
            EquipmentPurchase shop = VehicleSystem.Current.Purchase;
            Assert.AreNotEqual(BuyResult.Success, shop.TryBuy(MineSetup.Excavator, out _), "no more excavators for sale");
            Assert.AreNotEqual(BuyResult.Success, shop.TryBuy(MineSetup.Truck, out _), "no more trucks for sale");
            Assert.Greater(VehicleSystem.Current.Fleet.Count, 0);
            Assert.IsFalse(GuardSystem.Current.Hiring.HasFreePlace, "every guard place is taken");
            StringAssert.DoesNotContain("refused", DevCrowd.LastReport);
        }

        [UnityTest]
        public IEnumerator Fill_MoreThanTheCard_RaisesTheLimitInMemoryOnly()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.IsTrue(DevCrowd.Fill(30));
            yield return WaitForFill();

            Assert.AreEqual(30, workers.Hiring.MaxWorkers);
            Assert.AreEqual(30, workers.Roster.Count, "30 workers hired through the market");
            StringAssert.Contains("worker limit " + _cardLimit + " -> 30", DevCrowd.LastReport);
            Assert.IsFalse(workers.Hiring.DevSetMaxWorkers(29), "never below the workers already hired");
            Assert.IsFalse(workers.Hiring.DevSetMaxWorkers(Data.WorkerRulesDefinition.MaxWorkersLimit + 1), "never above the card's top limit");
        }
    }
}
