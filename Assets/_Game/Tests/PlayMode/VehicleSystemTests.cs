using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 068: the vehicle system in the real scene — under GameBootstrap with the domains, its equipment cards checked at game start
    /// (Basic Excavator, Basic Dump Truck).
    /// (장비 시스템: 장면의 GameBootstrap 아래, 시작 때 장비 카드 2종 검사)
    /// </summary>
    public class VehicleSystemTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        [Test]
        public void VehicleSystem_StartsWithTheDomains_AndKnowsBothModels()
        {
            VehicleSystem system = VehicleSystem.Current;
            Assert.IsNotNull(system, "Vehicles started");
            Assert.AreSame(GameBootstrap.Instance.transform, system.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.Domains + 10, system.InitOrder, "starts right after mining, before workers");
            Assert.IsNotNull(system.Fleet, "STEP 069: owned equipment");
            Assert.AreEqual("vehicles.fleet", system.Fleet.SaveKey);
            Assert.AreEqual(2, system.Models.Count);
            Assert.AreEqual(EquipmentCategory.Excavator, system.Models.FindCard("equipment.excavator_basic").Category);
            Assert.AreEqual(EquipmentCategory.DumpTruck, system.Models.FindCard("equipment.dump_truck_basic").Category);
            Assert.IsTrue(system.Models.TryGetStats("equipment.excavator_basic", out EquipmentStats ex));
            Assert.AreEqual(4000, ex.PurchasePrice);
            Assert.AreEqual(2000, ex.WorkKilogramsPerHour);
        }
    }
}
