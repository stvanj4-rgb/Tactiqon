using System;
using System.Collections.Generic;
using Tactiqon.Application.Career;
using Tactiqon.Application.Transfers;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Application.Seasons
{
    /// <summary>
    /// Keeps the career date and world-wide daily simulation in sync between weekly league matchdays.
    /// The first call processes the career's starting date; later calls advance seven days.
    /// </summary>
    public sealed class CareerCalendarProcessor
    {
        private readonly WorldDailyProcessor _dailyProcessor;
        private readonly WorldWeeklyPayrollProcessor _payrollProcessor = new WorldWeeklyPayrollProcessor();

        public WorldWeeklyPayrollReport LastPayrollReport { get; private set; }

        public CareerCalendarProcessor(WorldDailyProcessor dailyProcessor = null)
        {
            _dailyProcessor = dailyProcessor ?? new WorldDailyProcessor();
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 17;
                foreach (char character in value) hash = hash * 31 + character;
                return hash;
            }
        }

        private static void ProcessAiTransferMarketDay(GeneratedFootballWorld world,
            CareerState career, DateTime date)
        {
            // AI recruitment is part of the career calendar, so every club competes
            // for targets even when the user is not opening the transfer-market screen.
            TransferMarket market = TransferMarket.ForWorld(world);
            market.ReviewPlayerRequests(date, career.ActiveClubId);
            // Representatives proactively circulate a small shortlist before the
            // wider AI recruitment scan. Generated bids remain ordinary pending
            // offers and any bid involving the managed club still requires user action.
            market.GenerateAgentMarketOutreach(
                career.ActiveClubId, date, world.Seed ^ date.DayOfYear);
            market.GenerateAiMarketInterest(
                career.ActiveClubId, date, world.Seed ^ date.DayOfYear);
        }

        public IReadOnlyList<WorldDailyReport> PrepareNextMatchday(
            GeneratedFootballWorld world, CareerState career, int trainingLoad, int medicalQuality)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (!world.TryGetClub(career.ActiveClubId, out Club managedClub))
                throw new InvalidOperationException("The active career club does not exist in the generated world.");
            // Every club controlled by the user must have a B-team, even when AI clubs
            // are allowed to operate without one.
            if (!managedClub.Squads.IsBTeamUnlocked)
                managedClub.Squads.CreateBTeam();
            BTeamSquadGenerator.EnsureManagedSquad(world, managedClub,
                world.Seed ^ StableHash(managedClub.Id), career.CurrentDate);

            var reports = new List<WorldDailyReport>();
            int daysToAdvance = world.IsDayProcessed(career.CurrentDate) ? 7 : 0;

            if (daysToAdvance == 0)
            {
                reports.Add(_dailyProcessor.ProcessDay(world, career.CurrentDate, trainingLoad, medicalQuality, career.ActiveClubId));
                ProcessAiTransferMarketDay(world, career, career.CurrentDate);
                LastPayrollReport = _payrollProcessor.ProcessWeek(world, career.CurrentDate);
                return reports.AsReadOnly();
            }

            for (int day = 0; day < daysToAdvance; day++)
            {
                DateTime nextDate = career.CurrentDate.AddDays(1);
                WorldDailyReport report = _dailyProcessor.ProcessDay(world, nextDate, trainingLoad, medicalQuality, career.ActiveClubId);
                // The full AI recruitment scan is intentionally weekly, not daily.
                // Pending offers, contract expiry, loan returns and player recovery still
                // run every day inside WorldDailyProcessor. This avoids repeating the
                // expensive all-world scouting/agent search seven times per match week.
                if (day == daysToAdvance - 1)
                    ProcessAiTransferMarketDay(world, career, nextDate);
                career.AdvanceDay();
                reports.Add(report);
            }

            LastPayrollReport = _payrollProcessor.ProcessWeek(world, career.CurrentDate);
            return reports.AsReadOnly();
        }
    }
}
