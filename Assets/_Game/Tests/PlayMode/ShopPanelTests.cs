using System.Collections;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 070: the equipment shop in the real scene — the Shop button opens a window with the excavator and truck cards (price,
    /// performance, fuel, upkeep, needed TEC, owned / limit); Buy pays from the wallet and adds a machine at a parking spot;
    /// a model at its limit or out of reach of the money is greyed with the reason; Hire and Crew hide while the shop is open.
    /// (장비 구매 화면: Shop 버튼, 카드 2장, Buy → 돈 감소·장비 등록, 한도·돈 부족 회색)
    /// </summary>
    public class ShopPanelTests
    {
        private ShopPanel _shop;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            VehicleSystem.Current.Fleet.ResetToNewGame(); // the systems outlive scene loads; start from a new game
            EconomySystem.Current.Wallet.ResetToNewGame();
            _shop = Object.FindFirstObjectByType<ShopPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(_shop, "shop panel in the HUD");
        }

        [TearDown]
        public void TearDown()
        {
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        [Test]
        public void ShopButton_OpensTheCards_BuyPaysAndParks_LimitGreysOut()
        {
            Assert.IsFalse(_shop.IsOpen);
            Assert.IsTrue(_shop.OpenButton.gameObject.activeInHierarchy, "Shop button next to Hire and Crew");
            _shop.OpenButton.onClick.Invoke();
            Assert.IsTrue(_shop.IsOpen);
            Assert.IsFalse(GameObject.Find("HireButton"), "Hire hidden while the shop is open");
            Assert.IsFalse(GameObject.Find("CrewButton"), "Crew hidden while the shop is open");

            EquipmentCardView ex = _shop.Cards[0];
            EquipmentCardView truck = _shop.Cards[1];
            Assert.AreEqual("Basic Excavator", ex.NameText.text);
            Assert.AreEqual("Excavator", ex.KindText.text);
            Assert.AreEqual("Dig 2.00 t/h", ex.PerformanceText.text);
            Assert.AreEqual("Upkeep $150 / day", ex.UpkeepText.text);
            Assert.AreEqual("Needs TEC 40", ex.TechniqueText.text);
            Assert.AreEqual("Owned 0 / 2", ex.OwnedText.text);
            Assert.AreEqual("Buy $4,000", ex.BuyButtonText.text);
            Assert.IsTrue(ex.BuyButton.interactable);
            Assert.AreEqual("Basic Dump Truck", truck.NameText.text);
            Assert.AreEqual("Load 10.00 t", truck.PerformanceText.text);
            Assert.AreEqual("Owned 0 / 4", truck.OwnedText.text);
            StringAssert.StartsWith("Fuel ", ex.FuelText.text);

            ex.BuyButton.onClick.Invoke();
            Assert.AreEqual(6_000, EconomySystem.Current.Wallet.Balance, "$4,000 paid");
            Assert.AreEqual(1, VehicleSystem.Current.Fleet.Count);
            Assert.AreEqual("Owned 1 / 2", ex.OwnedText.text);
            StringAssert.StartsWith("Bought Basic Excavator", _shop.MessageText.text);

            ex.BuyButton.onClick.Invoke();
            Assert.AreEqual(2_000, EconomySystem.Current.Wallet.Balance);
            Assert.AreEqual("Owned 2 / 2", ex.OwnedText.text);
            Assert.AreEqual("Limit reached", ex.BuyButtonText.text);
            Assert.IsFalse(ex.BuyButton.interactable, "at the limit the button is grey");
            Assert.AreEqual("Need $3,000", truck.BuyButtonText.text, "$2,000 left: not enough for a truck");
            Assert.IsFalse(truck.BuyButton.interactable);

            _shop.CloseButton.onClick.Invoke();
            Assert.IsFalse(_shop.IsOpen);
            Assert.IsTrue(GameObject.Find("HireButton"), "Hire is back");
            Assert.IsTrue(_shop.OpenButton.gameObject.activeInHierarchy);
        }
    }
}
