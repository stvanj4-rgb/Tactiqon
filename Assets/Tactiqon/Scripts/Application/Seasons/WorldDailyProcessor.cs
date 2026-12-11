using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Advances recovery, training and club chemistry for every club on one calendar day.</summary>
    public sealed class WorldDailyProcessor
    {
        public WorldDailyReport ProcessDay(GeneratedFootballWorld world, DateTime date,
            int trainingLoad, int medicalQuality)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (world.IsDayProcessed(date))
                throw new InvalidOperationException("This world date has already been processed.");

            var reports = new List<ClubDailyReport>();
            foreach (Club club in world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
                reports.Add(ClubDailyProcessor.ProcessDay(club, date, trainingLoad, medicalQuality));

            world.MarkDayProcessed(date);
            return new WorldDailyReport(date.Date, reports);
        }
    }
}