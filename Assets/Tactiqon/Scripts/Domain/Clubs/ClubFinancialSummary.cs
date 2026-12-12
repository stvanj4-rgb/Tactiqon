using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Immutable income and expense totals for a half-open date range.</summary>
    public sealed class ClubFinancialSummary
    {
        public DateTime FromDate { get; }
        public DateTime ToDateExclusive { get; }
        public long Income { get; }
        public long Expenses { get; }
        public long NetResult => checked(Income - Expenses);
        public int IncomeTransactionCount { get; }
        public int ExpenseTransactionCount { get; }

        public ClubFinancialSummary(DateTime fromDate, DateTime toDateExclusive,
            long income, long expenses, int incomeTransactionCount, int expenseTransactionCount)
        {
            if (toDateExclusive.Date <= fromDate.Date)
                throw new ArgumentException("Summary end date must follow its start date.", nameof(toDateExclusive));
            if (income < 0 || expenses < 0 || incomeTransactionCount < 0 || expenseTransactionCount < 0)
                throw new ArgumentOutOfRangeException(nameof(income));
            FromDate = fromDate.Date;
            ToDateExclusive = toDateExclusive.Date;
            Income = income;
            Expenses = expenses;
            IncomeTransactionCount = incomeTransactionCount;
            ExpenseTransactionCount = expenseTransactionCount;
        }
    }
}