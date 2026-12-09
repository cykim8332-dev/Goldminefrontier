using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Wages for a finished game day were handled (STEP 060): sent once per day at midnight, after every payment.
    /// (하루 급여 지급 완료: 자정에 하루 한 번)
    /// </summary>
    public readonly struct PayrollPaidEvent : IGameEvent
    {
        public PayrollPaidEvent(int day, long paidTotal, int paidWorkers, int unpaidWorkers, long owedTotal)
        {
            Day = day;
            PaidTotal = paidTotal;
            PaidWorkers = paidWorkers;
            UnpaidWorkers = unpaidWorkers;
            OwedTotal = owedTotal;
        }

        /// <summary>The game day these wages are for (the day that just ended).</summary>
        public int Day { get; }

        /// <summary>Dollars paid now (back pay and this day's wages).</summary>
        public long PaidTotal { get; }

        /// <summary>Workers who got this day's wage.</summary>
        public int PaidWorkers { get; }

        /// <summary>Workers still owed money after paying (they do not work until paid).</summary>
        public int UnpaidWorkers { get; }

        /// <summary>All wages still owed, dollars.</summary>
        public long OwedTotal { get; }

        public override string ToString() => "Payroll day " + Day + ": paid $" + PaidTotal + " to " + PaidWorkers + ", " + UnpaidWorkers + " unpaid, $" + OwedTotal + " owed";
    }
}
