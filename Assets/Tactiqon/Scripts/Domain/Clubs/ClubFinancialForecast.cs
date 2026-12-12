using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>
    /// Conservative monthly cash-flow estimate based on recurring sponsor instalments,
    /// current player and staff wages, and fixed stadium operating costs.
    /// Variable matchday, transfer and prize income is intentionally excluded.
    /// </summary>
    public sealed class ClubFinancialForecast
    {
        public DateTime ForecastDate { get; }
        public long CurrentBalance { get; }
        public long MonthlySponsorIncome { get; }
        public long WeeklyPayroll { get; }
        public long MonthlyPayroll { get; }
        public long MonthlyStadiumCosts { get; }
        public long FixedMonthlyIncome { get; }
        public long FixedMonthlyExpenses { get; }
        public long ProjectedMonthlyNet { get; }
        public long RemainingWeeklyWageBudget { get; }
        public double? EstimatedRunwayMonths { get; }
        public bool HasMonthlyDeficit => ProjectedMonthlyNet < 0;

        private ClubFinancialForecast(DateTime date, Club club, long sponsorIncome,
            long monthlyPayroll, long stadiumCosts)
        {
            ForecastDate = date.Date;
            CurrentBalance = club.Finances.Balance;
            MonthlySponsorIncome = sponsorIncome;
            WeeklyPayroll = club.Finances.WeeklyWageTotal;
            MonthlyPayroll = monthlyPayroll;
            MonthlyStadiumCosts = stadiumCosts;
            FixedMonthlyIncome = sponsorIncome;
            FixedMonthlyExpenses = checked(monthlyPayroll + stadiumCosts);
            ProjectedMonthlyNet = checked(FixedMonthlyIncome - FixedMonthlyExpenses);
            RemainingWeeklyWageBudget = club.Finances.RemainingWeeklyWageBudget;
            EstimatedRunwayMonths = ProjectedMonthlyNet < 0
                ? (double)CurrentBalance / -(double)ProjectedMonthlyNet
                : (double?)null;
        }

        public static ClubFinancialForecast Calculate(Club club, DateTime date)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));

            long sponsorIncome = 0;
            foreach (SponsorshipAgreement sponsor in club.Commercial.Sponsors)
            {
                if (sponsor.IsActive(date))
                    sponsorIncome = checked(sponsorIncome + sponsor.AnnualValue / 12);
            }

            long weeklyPayroll = club.Finances.WeeklyWageTotal;
            long monthlyPayroll = checked((long)Math.Ceiling(weeklyPayroll * 52m / 12m));
            return new ClubFinancialForecast(date, club, sponsorIncome,
                monthlyPayroll, club.Commercial.Stadium.MonthlyOperatingCost);
        }
    }
}
