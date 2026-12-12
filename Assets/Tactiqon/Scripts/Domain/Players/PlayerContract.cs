using System;
namespace Tactiqon.Domain.Players
{
    public sealed class PlayerContract
    {
        public DateTime StartDate { get; private set; }
        public DateTime EndDate { get; private set; }
        public long WeeklyWage { get; private set; }
        public bool IsExpired(DateTime date) => date.Date > EndDate.Date;
        public int RemainingDays(DateTime date) => Math.Max(0, (EndDate.Date - date.Date).Days);
        public PlayerContract(DateTime startDate, DateTime endDate, long weeklyWage)
        {
            if (endDate.Date <= startDate.Date) throw new ArgumentException("Contract end must be after its start.");
            if (weeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(weeklyWage));
            StartDate = startDate.Date; EndDate = endDate.Date; WeeklyWage = weeklyWage;
        }
        public void Renew(DateTime newEndDate, long newWeeklyWage)
        {
            if (newEndDate.Date <= EndDate.Date) throw new ArgumentException("Renewal must extend the current contract.");
            if (newWeeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(newWeeklyWage));
            EndDate = newEndDate.Date; WeeklyWage = newWeeklyWage;
        }
        public void Transfer(DateTime date, DateTime newEndDate, long newWeeklyWage)
        {
            if (newEndDate.Date <= date.Date) throw new ArgumentException("New contract must be valid after transfer.");
            if (newWeeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(newWeeklyWage));
            StartDate = date.Date; EndDate = newEndDate.Date; WeeklyWage = newWeeklyWage;
        }
    }
}