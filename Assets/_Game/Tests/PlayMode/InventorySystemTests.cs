using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 042: the inventory system in the real scene — under GameBootstrap after the economy, starts with the
    /// gold vault (5,000 g), ore storage (200 t each ore type) and fuel tank (2,000 L, 500 L inside), uses Storage ids,
    /// announces changes on the game's EventBus, refuses overfilling.
    /// (중앙 재고 시스템: 경제 다음에 시작, 금 창고·광석 저장소·연료 탱크, 게임 버스 알림, 넘치면 거절)
    /// </summary>
    public class InventorySystemTests
    {
        private InventorySystem _system;
        private int _stockEvents;
        private InventoryChangedEvent _lastEvent;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _system = InventorySystem.Current;
            Assert.IsNotNull(_system, "Inventory started");
            _system.Inventory.ResetToNewGame(); // the system outlives scene loads; start every test from a new game
            _stockEvents = 0;
            GameBootstrap.Instance.Events.Subscribe<InventoryChangedEvent>(OnStock);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Events.Unsubscribe<InventoryChangedEvent>(OnStock);
            }
            if (InventorySystem.Current != null)
            {
                InventorySystem.Current.Inventory.ResetToNewGame();
            }
        }

        private void OnStock(InventoryChangedEvent e)
        {
            _stockEvents++;
            _lastEvent = e;
        }

        [Test]
        public void InventorySystem_IsSetUp_WithStartingStorages()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _system.transform.parent, "child of GameBootstrap");
            Assert.Greater(_system.InitOrder, SystemInitOrder.Economy, "starts after the economy");
            Assert.Less(_system.InitOrder, SystemInitOrder.Domains, "starts before mining and processing");

            Inventory inventory = _system.Inventory;
            Assert.AreEqual(4, inventory.StorageCount, "STEP 076: the crusher hopper too");
            GameId vault = _system.FindStorageFor(ResourceType.Gold);
            GameId ore = _system.FindStorageFor(ResourceType.RawOre);
            GameId fuel = _system.FindStorageFor(ResourceType.Fuel);
            Assert.AreEqual(EntityKind.Storage, vault.Kind);
            Assert.AreEqual("금 창고", inventory.GetName(vault));
            Assert.AreEqual("광석 저장소", inventory.GetName(ore));
            Assert.AreEqual("연료 탱크", inventory.GetName(fuel));
            Assert.AreEqual(5_000_000, inventory.GetCapacity(vault, ResourceType.Gold), "5,000 g");
            Assert.AreEqual(200_000, inventory.GetCapacity(ore, ResourceType.RawOre), "200 t");
            Assert.AreEqual(200_000, inventory.GetCapacity(ore, ResourceType.CrushedOre), "200 t");
            Assert.AreEqual(2_000_000, inventory.GetCapacity(fuel, ResourceType.Fuel), "2,000 L");
            Assert.AreEqual(500_000, inventory.GetAmount(fuel, ResourceType.Fuel), "starts with 500 L");
            Assert.AreEqual(0, inventory.TotalAmount(ResourceType.Gold));
            Assert.AreEqual(ore, _system.FindStorageFor(ResourceType.CrushedOre));
            GameId crusher = inventory.StorageIds[3];
            Assert.AreEqual("쇄석기", inventory.GetName(crusher));
            Assert.AreEqual(20_000, inventory.GetCapacity(crusher, ResourceType.RawOre), "20 t hopper (STEP 076)");
            Assert.AreEqual(20_000, inventory.GetCapacity(crusher, ResourceType.CrushedOre), "20 t crushed-ore output (STEP 083)");
            Assert.AreEqual(0, inventory.GetAmount(crusher, ResourceType.CrushedOre));
        }

        [Test]
        public void StockChanges_UseNewTransactionIds_AndPublishOnGameBus()
        {
            Inventory inventory = _system.Inventory;
            GameId vault = _system.FindStorageFor(ResourceType.Gold);
            GameId first = _system.NewTransactionId();
            Assert.AreEqual(EntityKind.Transaction, first.Kind);
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(first, vault, ResourceType.Gold, 12_345, "test.gold"));
            Assert.AreEqual(1, _stockEvents);
            Assert.AreEqual("gold", _lastEvent.ResourceKey);
            Assert.AreEqual(12_345, _lastEvent.NewAmount);
            Assert.AreEqual(InventoryResult.DuplicateTransaction, inventory.TryAdd(first, vault, ResourceType.Gold, 12_345, "test.gold"));
            Assert.AreNotEqual(first, _system.NewTransactionId());
            Assert.AreEqual(12_345, inventory.GetAmount(vault, ResourceType.Gold));
        }

        [Test]
        public void Transfer_BetweenStorages_KeepsTheTotal_AndPublishesBothSides()
        {
            // STEP 043
            Inventory inventory = _system.Inventory;
            GameId tank = _system.FindStorageFor(ResourceType.Fuel);
            Assert.IsTrue(inventory.TryCreateStorage(new StorageSetup("Excavator tank").Holds(ResourceType.Fuel, 300_000), out GameId machine));
            Assert.AreEqual(EntityKind.Storage, machine.Kind);
            long total = inventory.TotalAmount(ResourceType.Fuel);

            long movable = inventory.GetMovableAmount(tank, machine, ResourceType.Fuel, 1_000_000);
            Assert.AreEqual(300_000, movable, "limited by the machine tank");
            GameId tx = _system.NewTransactionId();
            Assert.AreEqual(InventoryResult.Success, inventory.TryTransfer(tx, tank, machine, ResourceType.Fuel, movable, "refuel"));
            Assert.AreEqual(200_000, inventory.GetAmount(tank, ResourceType.Fuel));
            Assert.AreEqual(300_000, inventory.GetAmount(machine, ResourceType.Fuel));
            Assert.AreEqual(total, inventory.TotalAmount(ResourceType.Fuel), "total preserved");
            Assert.AreEqual(2, _stockEvents, "both sides announced on the game bus");
            Assert.AreEqual(tx, _lastEvent.TransactionId);
            Assert.AreEqual(InventoryResult.DuplicateTransaction, inventory.TryTransfer(tx, tank, machine, ResourceType.Fuel, 1, "refuel"));
        }

        [Test]
        public void Overfilling_IsRefused_AndStockStaysWithinCapacity()
        {
            Inventory inventory = _system.Inventory;
            GameId fuel = _system.FindStorageFor(ResourceType.Fuel);
            long free = inventory.GetFreeSpace(fuel, ResourceType.Fuel);
            Assert.AreEqual(InventoryResult.NotEnoughSpace, inventory.TryAdd(_system.NewTransactionId(), fuel, ResourceType.Fuel, free + 1, "test.fuel"));
            Assert.AreEqual(500_000, inventory.GetAmount(fuel, ResourceType.Fuel));
            Assert.AreEqual(InventoryResult.NotEnoughStock, inventory.TryRemove(_system.NewTransactionId(), fuel, ResourceType.Fuel, 500_001, "test.fuel"));
            Assert.AreEqual(500_000, inventory.GetAmount(fuel, ResourceType.Fuel));
            Assert.AreEqual(0, _stockEvents);
        }
    }
}
