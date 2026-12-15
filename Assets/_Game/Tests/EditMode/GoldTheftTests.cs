using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 104 (done criterion: the vault loses exactly the gold thieves took) — up to 50 g a thief, less when the vault holds less,
    /// all at once when the steal time is over (one Steal order, never a second), nothing when caught or driven off before that, an
    /// empty vault makes the thief run at once, a thief steals once, the vault plus what thieves carry keeps the gold there was.
    /// (금 탈취: 최대 50 g·적으면 있는 만큼, 10분 뒤 한 번에, 중간에 잡히면 0, 빈 창고 즉시 도주, 중복 방지, 금 총량 보존)
    /// </summary>
    public class GoldTheftTests
    {
        private const long Gram = 1000;
        private static readonly GameId T1 = new GameId(EntityKind.Thief, 1);
        private static readonly GameId T2 = new GameId(EntityKind.Thief, 2);
        private static readonly Vector3 Entrance = new Vector3(12f, 0f, -15f);

        private Inventory _inventory;
        private StolenGoldLedger _ledger;
        private EventBus _events;
        private GameId _vault;
        private long _nextTx;
        private long _nextStorage;
        private readonly List<GoldStolenEvent> _stolen = new List<GoldStolenEvent>();

        [SetUp]
        public void SetUp()
        {
            _nextTx = 0;
            _nextStorage = 0;
            _stolen.Clear();
            _events = new EventBus();
            _events.Subscribe<GoldStolenEvent>(e => _stolen.Add(e));
            var setups = new List<StorageSetup> { new StorageSetup("금 창고").Holds(ResourceType.Gold, 5_000 * Gram) };
            _inventory = new Inventory(_events, setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _vault = _inventory.StorageIds[0];
            _ledger = new StolenGoldLedger(_inventory, Tx, 50 * Gram, _events);
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutGold(long mg) => Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, mg, "test"));

        private long Vault => _inventory.GetAmount(_vault, ResourceType.Gold);

        [Test]
        public void Thief_Takes50g_TheVaultLosesExactlyThat_AndItIsWrittenDown()
        {
            PutGold(120 * Gram);
            Assert.IsTrue(_ledger.TrySteal(T1, _vault, out long taken));
            Assert.AreEqual(50 * Gram, taken);
            Assert.AreEqual(70 * Gram, Vault, "the vault lost exactly what the thief took");
            Assert.AreEqual(50 * Gram, _ledger.CarriedBy(T1));
            Assert.IsTrue(_ledger.TryGet(T1, out StolenGold record));
            Assert.AreEqual(_vault, record.StorageId);
            Assert.IsTrue(_inventory.IsProcessed(record.TransactionId), "one inventory transaction");
            Assert.AreEqual(1, _stolen.Count);
            Assert.AreEqual(T1, _stolen[0].ThiefId);
            Assert.AreEqual(50 * Gram, _stolen[0].Milligrams);
            Assert.AreEqual("Thief stole 50.00 g!", RaidFormat.StoleText(taken));
        }

        [Test]
        public void LessThan50gInTheVault_TakesWhatThereIs_EmptyVaultGivesNothing()
        {
            PutGold(12_345);
            Assert.IsTrue(_ledger.TrySteal(T1, _vault, out long taken));
            Assert.AreEqual(12_345, taken);
            Assert.AreEqual(0, Vault);
            Assert.IsFalse(_ledger.TrySteal(T2, _vault, out taken), "nothing left");
            Assert.AreEqual(0, taken);
            Assert.IsFalse(_ledger.HasStolen(T2));
            Assert.AreEqual(1, _stolen.Count);
        }

        [Test]
        public void AThiefStealsOnce_ASecondTryTakesNothing()
        {
            PutGold(200 * Gram);
            Assert.IsTrue(_ledger.TrySteal(T1, _vault, out _));
            Assert.IsFalse(_ledger.TrySteal(T1, _vault, out long again));
            Assert.AreEqual(0, again);
            Assert.AreEqual(150 * Gram, Vault);
            Assert.AreEqual(50 * Gram, _ledger.CarriedBy(T1));
        }

        [Test]
        public void ManyThefts_VaultPlusCarriedGold_StaysTheSame()
        {
            const long start = 333_333;
            PutGold(start);
            for (int i = 1; i <= 10; i++)
            {
                _ledger.TrySteal(new GameId(EntityKind.Thief, i), _vault, out _);
                Assert.AreEqual(start, Vault + _ledger.TotalCarried, "no gold made or lost");
            }
            Assert.AreEqual(0, Vault);
            Assert.AreEqual(7, _ledger.Count, "6 full 50 g and one with the last 33.333 g");
        }

        [Test]
        public void Tactics_StealOrderOnceWhenTheTimeIsOver_ThenRuns()
        {
            var tactics = new ThiefTactics(ThiefBehaviour.Default);
            tactics.SetEdge(-28.5f, -28.5f, 28.5f, 28.5f);
            var thieves = new List<ThiefSense> { Sense(T1, Entrance) };
            var vaults = new List<VaultSighting> { new VaultSighting(1, Entrance, true) };
            var orders = new List<ThiefOrder>();
            tactics.Think(0d, 600, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefMode.Stealing, tactics.ModeOf(T1));
            tactics.Think(1d, 609, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefOrderKind.Hold, orders[0].Kind, "still stealing at 9 minutes");
            tactics.Think(2d, 610, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefOrderKind.Steal, orders[0].Kind, "the gold is taken at 10 minutes");
            Assert.IsTrue(tactics.StealOrdered(T1));
            tactics.Think(3d, 611, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefMode.Fleeing, tactics.ModeOf(T1));
            Assert.AreEqual(ThiefOrderKind.MoveTo, orders[0].Kind, "runs");
            for (int i = 0; i < 5; i++)
            {
                tactics.Think(4d + i, 612 + i, thieves, vaults, null, orders);
                Assert.AreNotEqual(ThiefOrderKind.Steal, orders[0].Kind, "never a second Steal");
            }
        }

        [Test]
        public void Tactics_EmptyVaultOnArrival_RunsAtOnceWithoutAStealOrder()
        {
            var tactics = new ThiefTactics(ThiefBehaviour.Default);
            tactics.SetEdge(-28.5f, -28.5f, 28.5f, 28.5f);
            var thieves = new List<ThiefSense> { Sense(T1, Entrance) };
            var vaults = new List<VaultSighting> { new VaultSighting(1, Entrance, false) };
            var orders = new List<ThiefOrder>();
            tactics.Think(0d, 600, thieves, vaults, null, orders); // arrives
            tactics.Think(1d, 600, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefMode.Fleeing, tactics.ModeOf(T1), "nothing to steal: does not wait");
            Assert.AreEqual(ThiefOrderKind.MoveTo, orders[0].Kind);
            Assert.IsFalse(tactics.StealOrdered(T1));
        }

        [Test]
        public void Tactics_CaughtOrHurtBeforeTheTime_NoStealOrder()
        {
            var tactics = new ThiefTactics(ThiefBehaviour.Default);
            tactics.SetEdge(-28.5f, -28.5f, 28.5f, 28.5f);
            var thieves = new List<ThiefSense> { Sense(T1, Entrance) };
            var vaults = new List<VaultSighting> { new VaultSighting(1, Entrance, true) };
            var orders = new List<ThiefOrder>();
            tactics.Think(0d, 600, thieves, vaults, null, orders);
            thieves[0] = Sense(T1, Entrance, 15); // hurt below 18: runs away hurt at 5 minutes
            tactics.Think(1d, 605, thieves, vaults, null, orders);
            Assert.AreEqual(ThiefMode.Fleeing, tactics.ModeOf(T1));
            for (int i = 0; i < 10; i++)
            {
                tactics.Think(2d + i, 606 + i, thieves, vaults, null, orders);
                Assert.AreNotEqual(ThiefOrderKind.Steal, orders[0].Kind, "driven off before 10 minutes: takes nothing");
            }
            Assert.IsFalse(tactics.StealOrdered(T1));
        }

        private static ThiefSense Sense(GameId id, Vector3 at, int health = 60) => new ThiefSense
        {
            Id = id, Position = at, Health = health, MaxHealth = 60, AttackRange = 1.5f, LastHitBy = GameId.None, LastHitTime = -100d,
        };
    }
}
