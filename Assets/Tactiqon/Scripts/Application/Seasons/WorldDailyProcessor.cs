using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Application.Transfers;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Advances recovery, training and club chemistry for every club on one calendar day.</summary>
    public sealed class WorldDailyProcessor
    {
        public WorldDailyReport ProcessDay(GeneratedFootballWorld world, DateTime date,
            int trainingLoad, int medicalQuality, string managedClubId = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (world.IsDayProcessed(date))
                throw new InvalidOperationException("This world date has already been processed.");

            // Contract expiry is a world-level lifecycle event, not a UI action.
            // Process it daily so expired players become available to every club as free agents.
            TransferMarket transferMarket = TransferMarket.ForWorld(world);
            transferMarket.ProcessDueLoanReturns(date);
            transferMarket.ProcessExpiredContracts(date);
            transferMarket.ProcessPendingOffers(date, managedClubId);
            transferMarket.CompleteAcceptedAiTransfers(date, managedClubId);
            transferMarket.ReviewPlayerRequests(date, managedClubId);

            var reports = new List<ClubDailyReport>();
            foreach (Club club in world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                club.Commercial.ProcessMonthlySponsorPayments(date, club.Finances);
                club.Commercial.ProcessMonthlyStadiumOperations(date, club.Finances);
                club.Finances.SettleOutstandingPayrollObligations(date);
                reports.Add(ClubDailyProcessor.ProcessDay(club, date, trainingLoad, medicalQuality));
            }

            world.MarkDayProcessed(date);
            return new WorldDailyReport(date.Date, reports);
        }
    }
}