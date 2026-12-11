using System;
namespace Tactiqon.Domain.Clubs
{
    public enum FinancialTransactionType { TransferIncome, TransferExpense, WagePayment, StaffWage, Sponsorship, PrizeMoney, OtherIncome, OtherExpense }
    public sealed class FinancialTransaction
    {
        public string Id { get; }
        public DateTime Date { get; }
        public FinancialTransactionType Type { get; }
        public long Amount { get; }
        public string Description { get; }
        public FinancialTransaction(string id, DateTime date, FinancialTransactionType type, long amount, string description)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Transaction id is required.");
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Id = id; Date = date.Date; Type = type; Amount = amount; Description = description ?? string.Empty;
        }
    }
}