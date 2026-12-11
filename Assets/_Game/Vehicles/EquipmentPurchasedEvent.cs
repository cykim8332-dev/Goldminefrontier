using GoldMineFrontier.Core;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>A machine was bought (STEP 070): published once by <see cref="EquipmentPurchase"/> after paying and registering. (장비 구매 알림)</summary>
    public readonly struct EquipmentPurchasedEvent : IGameEvent
    {
        public EquipmentPurchasedEvent(GameId equipmentId, string modelId, long price, GameId transactionId)
        {
            EquipmentId = equipmentId;
            ModelId = modelId;
            Price = price;
            TransactionId = transactionId;
        }

        public GameId EquipmentId { get; }
        public string ModelId { get; }

        /// <summary>Dollars paid.</summary>
        public long Price { get; }

        /// <summary>The wallet transaction of the payment.</summary>
        public GameId TransactionId { get; }

        public override string ToString() => "Bought " + ModelId + " as " + EquipmentId + " for $" + Price;
    }
}
