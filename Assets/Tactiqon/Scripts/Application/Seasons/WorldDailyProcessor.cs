using System;
using System.Collections.Generic;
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

            var reports = new List<ClubDailyReport>();
            long commercialMilliseconds = 0;
            long payrollMilliseconds = 0;
            long recoveryMilliseconds = 0;
            // A weekly calendar can advance across seven consecutive dates. The first
            // processed date in any month is guaranteed to fall in days 1–7, so monthly
            // sponsor and stadium checks only need to run in that window. This avoids
            // repeatedly scanning every club's ever-growing financial ledger each day.
            bool processMonthlyCommercials = date.Day <= 7 ||
                !world.IsDayProcessed(date.AddDays(-1));
            foreach (Club club in world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                if (processMonthlyCommercials)
                {
                    var commercialTimer = Stopwatch.StartNew();
                    club.Commercial.ProcessMonthlySponsorPayments(date, club.Finances);
                    club.Commercial.ProcessMonthlyStadiumOperations(date, club.Finances);
                    commercialTimer.Stop();
                    commercialMilliseconds += commercialTimer.ElapsedMilliseconds;
                }

                var payrollTimer = Stopwatch.StartNew();
                club.Finances.SettleOutstandingPayrollObligations(date);
                payrollTimer.Stop();
                payrollMilliseconds += payrollTimer.ElapsedMilliseconds;

                var recoveryTimer = Stopwatch.StartNew();
                reports.Add(ClubDailyProcessor.ProcessDay(club, date, trainingLoad, medicalQuality, recalculateChemistry));
                recoveryTimer.Stop();
                recoveryMilliseconds += recoveryTimer.ElapsedMilliseconds;
            }
            LogPhase("Monthly commercial ledgers", commercialMilliseconds);
            LogPhase("Payroll arrears", payrollMilliseconds);
            LogPhase("Player recovery and chemistry", recoveryMilliseconds);

            world.MarkDayProcessed(date);
            return new WorldDailyReport(date.Date, reports);
        }

        private static void LogPhase(string phase, long milliseconds)
        {
            if (milliseconds >= 50)
                UnityEngine.Debug.LogWarning("[Tactiqon][Performance] " + phase + ": " +
                    milliseconds + " ms.");
        }
    }
}