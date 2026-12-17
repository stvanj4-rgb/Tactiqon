using System;
using Stopwatch = System.Diagnostics.Stopwatch;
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
                var dailyTimer = Stopwatch.StartNew();
                reports.Add(_dailyProcessor.ProcessDay(world, career.CurrentDate, trainingLoad, medicalQuality,
                    career.ActiveClubId, recalculateChemistry: true));
                dailyTimer.Stop();
                LogPhase("Daily world processing", dailyTimer.ElapsedMilliseconds);
                var marketTimer = Stopwatch.StartNew();
                ProcessAiTransferMarketDay(world, career, career.CurrentDate);
                marketTimer.Stop();
                LogPhase("AI transfer market", marketTimer.ElapsedMilliseconds);
                var payrollTimer = Stopwatch.StartNew();
                LastPayrollReport = _payrollProcessor.ProcessWeek(world, career.CurrentDate);
                payrollTimer.Stop();
                LogPhase("Weekly payroll", payrollTimer.ElapsedMilliseconds);
                return reports.AsReadOnly();
            }

            for (int day = 0; day < daysToAdvance; day++)
            {
                DateTime nextDate = career.CurrentDate.AddDays(1);
                WorldDailyReport report;
                if (world.IsDayProcessed(nextDate))
                {
                    // A mid-week cup or European fixture may have already processed
                    // this recovery day before the next world matchday was requested.
                    report = new WorldDailyReport(nextDate, new List<ClubDailyReport>());
                }
                else
                {
                    var dailyTimer = Stopwatch.StartNew();
                    report = _dailyProcessor.ProcessDay(world, nextDate, trainingLoad, medicalQuality,
                        career.ActiveClubId, recalculateChemistry: day == daysToAdvance - 1);
                    dailyTimer.Stop();
                    LogPhase("Daily world processing", dailyTimer.ElapsedMilliseconds);
                }
                // The full AI recruitment scan is intentionally weekly, not daily.
                // Pending offers, contract expiry, loan returns and player recovery still
                // run every day inside WorldDailyProcessor. This avoids repeating the
                // expensive all-world scouting/agent search seven times per match week.
                if (day == daysToAdvance - 1)
                {
                    var marketTimer = Stopwatch.StartNew();
                    ProcessAiTransferMarketDay(world, career, nextDate);
                    marketTimer.Stop();
                    LogPhase("AI transfer market", marketTimer.ElapsedMilliseconds);
                }
                career.AdvanceDay();
                reports.Add(report);
            }

            var weeklyPayrollTimer = Stopwatch.StartNew();
            LastPayrollReport = _payrollProcessor.ProcessWeek(world, career.CurrentDate);
            weeklyPayrollTimer.Stop();
            LogPhase("Weekly payroll", weeklyPayrollTimer.ElapsedMilliseconds);
            return reports.AsReadOnly();
        }

        /// <summary>
        /// Processes the recovery and club-lifecycle days between sequential managed
        /// fixtures without moving the career's weekly matchday anchor. The next normal
        /// seven-day advance will skip these dates but still advance the career clock.
        /// </summary>
        public IReadOnlyList<WorldDailyReport> ProcessInterveningDays(
            GeneratedFootballWorld world, CareerState career, DateTime nextMatchDate,
            int trainingLoad, int medicalQuality)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (nextMatchDate.Date <= career.CurrentDate.Date.AddDays(1))
                return Array.Empty<WorldDailyReport>();

            var reports = new List<WorldDailyReport>();
            DateTime firstUnprocessedDate = world.IsDayProcessed(career.CurrentDate.Date)
                ? career.CurrentDate.Date.AddDays(1) : career.CurrentDate.Date;
            for (DateTime date = firstUnprocessedDate;
                date < nextMatchDate.Date; date = date.AddDays(1))
            {
                if (world.IsDayProcessed(date)) continue;
                var timer = Stopwatch.StartNew();
                reports.Add(_dailyProcessor.ProcessDay(world, date,
                    trainingLoad, medicalQuality, career.ActiveClubId,
                    recalculateChemistry: false));
                timer.Stop();
                LogPhase("Intervening fixture recovery", timer.ElapsedMilliseconds);
            }
            return reports.AsReadOnly();
        }

        private static void LogPhase(string phase, long milliseconds)
        {
            if (milliseconds >= 50)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] " + phase + ": " +
                    milliseconds + " ms.");
        }
    }
}
