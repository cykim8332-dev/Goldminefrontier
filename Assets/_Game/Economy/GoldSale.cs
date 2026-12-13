using System;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Gold sales (STEP 086; developer decisions: a fixed $60 a gram from the economy card, sell buttons in the gold vault window, sell
    /// only whole dollars' worth). The ONE place gold is sold: <see cref="TrySell"/> checks everything first, takes the gold out of the
    /// vault and pays the money with the same transaction id (so a repeated request is refused by both), and puts the gold back if the
    /// payment is refused. Amounts are whole steps of <see cref="StepMilligrams"/> (50 mg at $60/g = $3), so the money is exact and any
    /// gold worth less than $1 stays in the vault.
    /// (금 판매: 검사 → 금 빼기 → 돈 넣기, 같은 거래 번호 · 실패 시 되돌림 · $1 단위로 나눠지는 만큼만)
    /// </summary>
    public sealed class GoldSale
    {
        public const string Reason = "sale.gold";
        public const string RefundReason = "sale.gold.refund";
        private const string LogCategory = "Economy";

        private readonly Inventory _inventory;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _vault;
        private readonly Func<GameId> _newTransactionId;

        public GoldSale(Inventory inventory, Wallet wallet, Func<GameId> vault, Func<GameId> newTransactionId, long pricePerGram)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _vault = vault ?? throw new ArgumentNullException(nameof(vault));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (pricePerGram <= 0 || pricePerGram > Money.MaxAmount)
            {
                throw new ArgumentOutOfRangeException(nameof(pricePerGram), "The gold price must be a positive amount of dollars.");
            }
            PricePerGram = pricePerGram;
            StepMilligrams = 1000 / Gcd(pricePerGram, 1000);
        }

        /// <summary>Price of 1 g of gold, whole dollars.</summary>
        public long PricePerGram { get; }

        /// <summary>Smallest gold amount worth whole dollars, mg (50 at $60/g; 1,000 / gcd(price, 1,000)).</summary>
        public long StepMilligrams { get; }

        /// <summary>Gold in the vault, mg (0 without a vault).</summary>
        public long GoldInVault
        {
            get
            {
                GameId vault = _vault();
                return vault.IsValid ? _inventory.GetAmount(vault, ResourceType.Gold) : 0;
            }
        }

        /// <summary>The most of <paramref name="requested"/> mg that can be sold: no more than the vault holds, rounded down to whole
        /// dollars' worth (the rest stays in the vault).</summary>
        public long SellableMilligrams(long requested)
        {
            long amount = Math.Min(requested, GoldInVault);
            return amount <= 0 ? 0 : amount - amount % StepMilligrams;
        }

        /// <summary>Dollars for <paramref name="milligrams"/> of gold (exact for whole steps; rounded down otherwise), or -1 if too large.</summary>
        public long ValueOf(long milligrams)
        {
            if (milligrams <= 0)
            {
                return 0;
            }
            long grams = milligrams / 1000;
            long rest = milligrams % 1000;
            if (!Money.TryMultiply(PricePerGram, grams, out long whole))
            {
                return -1;
            }
            long part = rest * PricePerGram / 1000; // rest < 1000 and price <= Money.MaxAmount: no overflow
            return Money.TryAdd(whole, part, out long total) ? total : -1;
        }

        /// <summary>Whether <paramref name="milligrams"/> can be sold now (for greying out buttons). Changes nothing.</summary>
        public GoldSaleResult Check(long milligrams)
        {
            GameId vault = _vault();
            if (!vault.IsValid || !_inventory.Holds(vault, ResourceType.Gold))
            {
                return GoldSaleResult.NoVault;
            }
            if (milligrams <= 0 || milligrams % StepMilligrams != 0)
            {
                return GoldSaleResult.InvalidAmount;
            }
            if (_inventory.GetAmount(vault, ResourceType.Gold) < milligrams)
            {
                return GoldSaleResult.NotEnoughGold;
            }
            long dollars = ValueOf(milligrams);
            if (dollars <= 0 || !Money.TryAdd(_wallet.Balance, dollars, out long after) || after > _wallet.MaxBalance)
            {
                return GoldSaleResult.WalletFull;
            }
            return GoldSaleResult.Success;
        }

        /// <summary>Sells <paramref name="milligrams"/> of gold from the vault for <see cref="ValueOf"/> dollars, as one sale with
        /// <paramref name="transactionId"/>. <paramref name="dollars"/> is what was paid (0 if refused). Anything but Success changes
        /// nothing.</summary>
        public GoldSaleResult TrySell(GameId transactionId, long milligrams, out long dollars)
        {
            dollars = 0;
            if (!transactionId.IsValid || transactionId.Kind != EntityKind.Transaction)
            {
                return GoldSaleResult.NoVault;
            }
            if (_inventory.IsProcessed(transactionId) || _wallet.IsProcessed(transactionId))
            {
                return GoldSaleResult.DuplicateTransaction;
            }
            GoldSaleResult check = Check(milligrams);
            if (check != GoldSaleResult.Success)
            {
                return check;
            }
            GameId vault = _vault();
            long value = ValueOf(milligrams);
            InventoryResult taken = _inventory.TryRemove(transactionId, vault, ResourceType.Gold, milligrams, Reason);
            if (taken != InventoryResult.Success)
            {
                GameLog.Warning(LogCategory, "Gold sale of " + milligrams + " mg refused by the vault: " + taken + ".");
                return GoldSaleResult.Failed;
            }
            MoneyResult paid = _wallet.TryAdd(transactionId, value, Reason);
            if (paid != MoneyResult.Success)
            {
                // put the gold back so nothing is lost (the room it left is still free)
                InventoryResult back = _inventory.TryAdd(_newTransactionId(), vault, ResourceType.Gold, milligrams, RefundReason);
                GameLog.Warning(LogCategory, "Gold sale payment of $" + value + " refused (" + paid + "); gold returned: " + back + ".");
                return paid == MoneyResult.ExceedsMaximum ? GoldSaleResult.WalletFull : GoldSaleResult.Failed;
            }
            dollars = value;
            GameLog.Info(LogCategory, "Sold " + milligrams + " mg of gold for $" + value + ".");
            return GoldSaleResult.Success;
        }

        private static long Gcd(long a, long b)
        {
            while (b != 0)
            {
                long t = a % b;
                a = b;
                b = t;
            }
            return a;
        }
    }
}
