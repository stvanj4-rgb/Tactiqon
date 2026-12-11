using System;
namespace Tactiqon.Domain.Transfers
{
    public sealed class TransferWindow
    {
        public DateTime StartDate { get; }
        public DateTime EndDate { get; }
        public bool IsOpen(DateTime date) => date.Date >= StartDate && date.Date <= EndDate;
        public TransferWindow(DateTime startDate, DateTime endDate)
        {
            if (endDate.Date < startDate.Date) throw new ArgumentException("Transfer window end precedes start.");
            StartDate = startDate.Date; EndDate = endDate.Date;
        }
        public static TransferWindow Summer(int year) => new TransferWindow(new DateTime(year, 7, 1), new DateTime(year, 8, 31));
        public static TransferWindow Winter(int year) => new TransferWindow(new DateTime(year, 1, 1), new DateTime(year, 1, 31));
    }
}