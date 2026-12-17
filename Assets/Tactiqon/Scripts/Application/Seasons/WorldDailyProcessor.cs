using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Stopwatch = System.Diagnostics.Stopwatch;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Application.Transfers;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Advances recovery, training and club chemistry for every club on one calendar day.</summary>
    public sealed class WorldDailyProcessor
    {
        public WorldDailyReport ProcessDay(GeneratedFootballWorld world, DateTime date,
            int trainingLoad, int medicalQuality, string managedClubId = null,
            bool recalculateChemistry = true)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (world.IsDayProcessed(date))
                throw new InvalidOperationException("This world date has already been processed.");

            // Contract expiry is a world-level lifecycle event, not a UI action.
            // Process it daily so expired players become available to every club as free agents.
            var transferTimer = Stopwatch.StartNew();
            TransferMarket transferMarket = TransferMarket.ForWorld(world);
            transferMarket.ProcessDueLoanReturns(date);
            transferMarket.ProcessExpiredContracts(date);
            transferMarket.ProcessPendingOffers(date, managedClubId);
            transferMarket.CompleteAcceptedAiTransfers(date, managedClubId);
            transferMarket.ProcessContingentTransferPayments(date);
            transferTimer.Stop();
            LogPhase("Transfer lifecycle", transferTimer.ElapsedMilliseconds);

            // Club state is isolated: transfers are already committed before this
            // phase, and each club owns its players, finances, dynamics and commercial
            // ledgers. Process clubs in parallel while preserving deterministic report
            // order. Cap worker concurrency to avoid saturating mobile devices.
            Club[] clubs = world.Clubs.Values
                .OrderBy(item => item.Id, StringComparer.Ordinal).ToArray();
            var reports = new ClubDailyReport[clubs.Length];
            long commercialMilliseconds = 0;
            long payrollMilliseconds = 0;
            long recoveryMilliseconds = 0;
            bool processMonthlyCommercials = date.Day <= 7 ||
                !world.IsDayProcessed(date.AddDays(-1));
            int workerCount = Math.Min(4, Math.Max(1, Environment.ProcessorCount));
            Parallel.For(0, clubs.Length,
                new ParallelOptions { MaxDegreeOfParallelism = workerCount }, index =>
            {
                Club club = clubs[index];
                if (processMonthlyCommercials)
                {
                    var commercialTimer = Stopwatch.StartNew();
                    club.Commercial.ProcessMonthlySponsorPayments(date, club.Finances);
                    club.Commercial.ProcessMonthlyStadiumOperations(date, club.Finances);
                    commercialTimer.Stop();
                    Interlocked.Add(ref commercialMilliseconds, commercialTimer.ElapsedMilliseconds);
                }

                var payrollTimer = Stopwatch.StartNew();
                club.Finances.SettleOutstandingPayrollObligations(date);
                payrollTimer.Stop();
                Interlocked.Add(ref payrollMilliseconds, payrollTimer.ElapsedMilliseconds);

                var recoveryTimer = Stopwatch.StartNew();
                reports[index] = ClubDailyProcessor.ProcessDay(club, date,
                    trainingLoad, medicalQuality, recalculateChemistry);
                recoveryTimer.Stop();
                Interlocked.Add(ref recoveryMilliseconds, recoveryTimer.ElapsedMilliseconds);
            });
            LogPhase("Monthly commercial ledgers", commercialMilliseconds);
            LogPhase("Payroll arrears", payrollMilliseconds);
            LogPhase("Player recovery and chemistry", recoveryMilliseconds);

            world.MarkDayProcessed(date);
            return new WorldDailyReport(date.Date, new List<ClubDailyReport>(reports));
        }

        private static void LogPhase(string phase, long milliseconds)
        {
            if (milliseconds >= 50)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] " + phase + ": " +
                    milliseconds + " ms.");
        }
    }
}