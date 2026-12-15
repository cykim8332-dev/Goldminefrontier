using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Central economy system (STEP 040). Put it on a child of GameBootstrap; it starts after time and input (InitOrder Economy).
    /// Creates the <see cref="Wallet"/> from the economy settings card (starting money, max money).
    /// Other systems call <see cref="TryEarn"/> / <see cref="TrySpend"/> (a new transaction id is issued for them),
    /// or Wallet.TryAdd / TrySpend with their own id when the same request might arrive twice.
    /// (중앙 경제 시스템: 설정 카드로 지갑을 만들고, 거래 번호를 발급해 입출금을 처리)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EconomySystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Economy";

        [Tooltip("Economy settings card (starting money, max money). Default: Data/Configs/Economy/Economy_Default.")]
        [SerializeField] private EconomyDefinition _economy;

        /// <summary>The running economy system, or null before start / after shutdown.</summary>
        public static EconomySystem Current { get; private set; }

        /// <summary>The player's money (null before start).</summary>
        public Wallet Wallet { get; private set; }

        /// <summary>The operating cost ledger (STEP 087; null before start). Domain systems register their cost sources here.</summary>
        public OperatingCosts OperatingCosts { get; private set; }

        private GoldSale _goldSale;

        /// <summary>Gold sales at the card's price (STEP 086; null until both the wallet and the inventory are running). The only way
        /// gold is sold.</summary>
        public GoldSale GoldSale
        {
            get
            {
                if (_goldSale == null && Wallet != null && InventorySystem.Current != null && InventorySystem.Current.Inventory != null)
                {
                    InventorySystem inventory = InventorySystem.Current;
                    _goldSale = new GoldSale(inventory.Inventory, Wallet, () => inventory.FindStorageFor(ResourceType.Gold),
                        NewTransactionId, _economy.GoldPricePerGram);
                }
                return _goldSale;
            }
        }

        /// <summary>The settings card in use.</summary>
        public EconomyDefinition Definition => _economy;

        public string SystemName => "Economy";

        public int InitOrder => SystemInitOrder.Economy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (_economy == null)
            {
                throw new InvalidOperationException("EconomySystem needs an Economy settings card.");
            }
            var errors = _economy.Validate();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Economy settings card '" + _economy.name + "' is invalid: " + string.Join(" ", errors));
            }
            EventBus events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            Wallet = new Wallet(events, _economy.StartingMoney, _economy.MaxMoney);
            int today = GameTimeSystem.Current != null && GameTimeSystem.Current.Clock != null ? GameTimeSystem.Current.Clock.Day : 1;
            OperatingCosts = new OperatingCosts(events, Wallet, NewTransactionId, today);
            GameBootstrap.Instance?.Saves.Register(Wallet, OperatingCosts); // STEP 107: part of the save file
            Current = this;
            GameLog.Info(LogCategory, "Wallet ready: " + Money.Format(Wallet.Balance) + " (max " + Money.Format(Wallet.MaxBalance) + ").", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Wallet = null;
            OperatingCosts = null;
            _goldSale = null;
        }

        /// <summary>A new, never-used transaction id (for callers that keep the id to protect against repeats).</summary>
        public GameId NewTransactionId()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("Transaction ids need the running GameBootstrap.");
            }
            return GameBootstrap.Instance.Ids.Next(EntityKind.Transaction);
        }

        /// <summary>Adds money with a new transaction id. <paramref name="transactionId"/> is None if nothing was tried.</summary>
        public MoneyResult TryEarn(long amount, string reason, out GameId transactionId)
        {
            transactionId = Wallet != null ? NewTransactionId() : GameId.None;
            return Wallet != null ? Wallet.TryAdd(transactionId, amount, reason) : MoneyResult.InvalidTransactionId;
        }

        /// <summary>Takes money with a new transaction id (check <see cref="Wallet"/>.CanAfford first to show prices greyed out).</summary>
        public MoneyResult TrySpend(long amount, string reason, out GameId transactionId)
        {
            transactionId = Wallet != null ? NewTransactionId() : GameId.None;
            return Wallet != null ? Wallet.TrySpend(transactionId, amount, reason) : MoneyResult.InvalidTransactionId;
        }
    }
}
