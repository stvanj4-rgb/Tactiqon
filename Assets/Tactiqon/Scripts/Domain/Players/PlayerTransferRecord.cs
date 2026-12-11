using System;
namespace Tactiqon.Domain.Players
{
    public sealed class PlayerTransferRecord
    {
        public DateTime Date { get; }
        public string FromClubId { get; }
        public string ToClubId { get; }
        public long Fee { get; }
        public long WeeklyWage { get; }
        public PlayerTransferRecord(DateTime date, string fromClubId, string toClubId, long fee, long weeklyWage)
        {
            if (string.IsNullOrWhiteSpace(fromClubId) && string.IsNullOrWhiteSpace(toClubId)) throw new ArgumentException("A transfer must have a source or destination club.");
            if (fee < 0 || weeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(fee));
            Date = date.Date; FromClubId = fromClubId; ToClubId = toClubId; Fee = fee; WeeklyWage = weeklyWage;
        }
    }
}