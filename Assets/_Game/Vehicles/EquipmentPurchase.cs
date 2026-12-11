using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Buying equipment (STEP 070, developer decisions). The only place equipment is bought.
    /// Order: check everything (known model, below its owned limit — excavator 2 · truck 4, a free parking spot, enough money)
    /// → pay the price once with a new transaction id (reason "buy.equipment") → register the machine at the first free spot with a
    /// full tank (<see cref="EquipmentFleet.TryAdd"/>) → one <see cref="EquipmentPurchasedEvent"/>. A refused purchase changes nothing;
    /// if registering fails after paying, the same amount is paid back (reason "buy.equipment.refund"). A purchase started from inside
    /// another purchase's events is refused (<see cref="BuyResult.Busy"/>), so repeated taps buy one machine each.
    /// (장비 구매 거래: 검사 → 한 번 지불 → 주차 칸에 등록 → 알림. 실패하면 그대로, 등록 실패는 환불, 연속 클릭에도 한 대씩)
    /// </summary>
    public sealed class EquipmentPurchase
    {
        public const string PaymentReason = "buy.equipment";
        public const string RefundReason = "buy.equipment.refund";

        /// <summary>A parking spot counts as taken when a machine stands within this many metres of it.</summary>
        public const float SpotRadius = 1f;

        private const string LogCategory = "Vehicles";

        private readonly EquipmentFleet _fleet;
        private readonly EquipmentModels _models;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly IReadOnlyList<ParkingSpot> _spots;
        private readonly EventBus _events;
        private bool _busy;

        public EquipmentPurchase(EquipmentFleet fleet, EquipmentModels models, Wallet wallet, Func<GameId> newTransactionId,
            IReadOnlyList<ParkingSpot> spots, EventBus events)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _spots = spots ?? throw new ArgumentNullException(nameof(spots));
            _events = events;
        }

        /// <summary>The parking spots, in fill order.</summary>
        public IReadOnlyList<ParkingSpot> Spots => _spots;

        /// <summary>How many machines of this model are owned.</summary>
        public int CountOwned(string modelId)
        {
            int count = 0;
            foreach (GameId id in _fleet.EquipmentIds)
            {
                if (_fleet.TryGet(id, out EquipmentState e) && e.DefinitionId == modelId)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>The first parking spot with no machine on it, or -1.</summary>
        public int FindFreeSpot()
        {
            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i] != null && !IsTaken(_spots[i]))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>What <see cref="TryBuy"/> would answer now, without changing anything (for greying out the buy button).</summary>
        public BuyResult CheckBuy(string modelId) => Check(modelId, out _, out _);

        /// <summary>Buys one machine of <paramref name="modelId"/>. Anything but Success changes nothing.</summary>
        public BuyResult TryBuy(string modelId, out GameId equipmentId)
        {
            equipmentId = GameId.None;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to buy " + modelId + ": another purchase is still being processed.");
                return BuyResult.Busy;
            }
            _busy = true;
            try
            {
                return Buy(modelId, out equipmentId);
            }
            finally
            {
                _busy = false;
            }
        }

        private BuyResult Buy(string modelId, out GameId equipmentId)
        {
            equipmentId = GameId.None;
            BuyResult check = Check(modelId, out EquipmentDefinition model, out ParkingSpot spot);
            if (check != BuyResult.Success)
            {
                return check;
            }
            GameId transactionId = _newTransactionId();
            MoneyResult paid = _wallet.TrySpend(transactionId, model.PurchasePrice, PaymentReason);
            if (paid != MoneyResult.Success)
            {
                return paid == MoneyResult.InsufficientFunds ? BuyResult.InsufficientFunds : BuyResult.PaymentFailed;
            }
            EquipmentResult added = _fleet.TryAdd(modelId, spot.X, spot.Z, spot.Heading, out GameId newId);
            if (added != EquipmentResult.Success)
            {
                MoneyResult refund = _wallet.TryAdd(_newTransactionId(), model.PurchasePrice, RefundReason);
                GameLog.Error(LogCategory, "Paid for " + model.DisplayName + " but could not register it (" + added + "); refund " + refund + ".");
                return BuyResult.RegisterFailed;
            }
            equipmentId = newId;
            GameLog.Info(LogCategory, "Bought " + model.DisplayName + " (" + newId + ") for $" + model.PurchasePrice + ", parked at " + spot + ".");
            _events?.Publish(new EquipmentPurchasedEvent(newId, modelId, model.PurchasePrice, transactionId));
            return BuyResult.Success;
        }

        private BuyResult Check(string modelId, out EquipmentDefinition model, out ParkingSpot spot)
        {
            spot = null;
            model = _models.FindCard(modelId);
            if (model == null)
            {
                return BuyResult.UnknownModel;
            }
            if (CountOwned(modelId) >= model.MaxOwned)
            {
                return BuyResult.LimitReached;
            }
            int free = FindFreeSpot();
            if (free < 0)
            {
                return BuyResult.NoParkingSpot;
            }
            spot = _spots[free];
            if (!_wallet.CanAfford(model.PurchasePrice))
            {
                return BuyResult.InsufficientFunds;
            }
            return BuyResult.Success;
        }

        private bool IsTaken(ParkingSpot spot)
        {
            foreach (GameId id in _fleet.EquipmentIds)
            {
                if (_fleet.TryGet(id, out EquipmentState e))
                {
                    float dx = e.X - spot.X;
                    float dz = e.Z - spot.Z;
                    if (dx * dx + dz * dz <= SpotRadius * SpotRadius)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
