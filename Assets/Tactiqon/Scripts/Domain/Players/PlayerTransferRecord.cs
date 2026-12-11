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
        public int SellOnPercentage { get; }
        public long AddOnBonus { get; }
        public PlayerTransferRecord(DateTime date, string fromClubId, string toClubId, long fee, long weeklyWage, int sellOnPercentage = 0, long addOnBonus = 0)
        {
            if (string.IsNullOrWhiteSpace(fromClubId) && string.IsNullOrWhiteSpace(toClubId)) throw new ArgumentException("A transfer must have a source or destination club.");
            if (fee < 0 || weeklyWage < 0 || sellOnPercentage < 0 || sellOnPercentage > 100 || addOnBonus < 0) throw new ArgumentOutOfRangeException(nameof(fee));
            Date = date.Date; FromClubId = fromClubId; ToClubId = toClubId; Fee = fee; WeeklyWage = weeklyWage;
            SellOnPercentage = sellOnPercentage; AddOnBonus = addOnBonus;
        }
    }
}