using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Save data for the <see cref="Wallet"/> (section "economy.wallet", version 1).
    /// Fields are public lowercase so Unity's JsonUtility can write them (save-data convention).
    /// (지갑 저장 데이터: 잔액, 최근 처리한 거래 번호, 잊어버린 번호의 상한)
    /// </summary>
    [Serializable]
    public sealed class WalletSaveData
    {
        /// <summary>Money in whole dollars.</summary>
        public long balance;

        /// <summary>Numbers of recently processed Transaction ids, oldest first (at most Wallet.RememberedTransactions).</summary>
        public List<long> recentTransactions = new List<long>();

        /// <summary>Highest transaction number that was forgotten; numbers up to this are treated as already processed.</summary>
        public long forgottenUpTo;
    }
}
