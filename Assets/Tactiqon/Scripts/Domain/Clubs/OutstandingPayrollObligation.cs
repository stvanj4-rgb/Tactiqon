using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>A dated weekly payroll amount that the club could not afford when due.</summary>
    [Serializable]
    public sealed class OutstandingPayrollObligation
    {
        public string Id { get; }
        public DateTime DueDate { get; }
        public long Amount { get; }

        public OutstandingPayrollObligation(string id, DateTime dueDate, long amount)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Payroll obligation ID is required.", nameof(id));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Payroll obligation amount must be positive.");
            Id = id;
            DueDate = dueDate.Date;
            Amount = amount;
        }
    }
}
