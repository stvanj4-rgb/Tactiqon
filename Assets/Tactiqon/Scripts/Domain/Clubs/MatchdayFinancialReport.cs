namespace Tactiqon.Domain.Clubs
{
    public sealed class MatchdayFinancialReport
    {
        public string MatchId { get; }
        public int Attendance { get; }
        public long TicketRevenue { get; }
        public long SponsorBonus { get; }
        public long MonthlySponsorIncome { get; }
        public long TotalIncome => TicketRevenue + SponsorBonus + MonthlySponsorIncome;

        internal MatchdayFinancialReport(string matchId, int attendance, long ticketRevenue,
            long sponsorBonus, long monthlySponsorIncome)
        {
            MatchId = matchId;
            Attendance = attendance;
            TicketRevenue = ticketRevenue;
            SponsorBonus = sponsorBonus;
            MonthlySponsorIncome = monthlySponsorIncome;
        }
    }
}