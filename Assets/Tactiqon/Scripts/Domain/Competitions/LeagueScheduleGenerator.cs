using System;
using System.Collections.Generic;

namespace Tactiqon.Domain.Competitions
{
    /// <summary>
    /// Creates a balanced double round-robin schedule: every club plays every other
    /// club twice, once at home and once away.
    /// </summary>
    public static class LeagueScheduleGenerator
    {
        public static IReadOnlyList<LeagueFixture> CreateDoubleRoundRobin(IReadOnlyList<string> clubIds)
        {
            if (clubIds == null) throw new ArgumentNullException(nameof(clubIds));
            if (clubIds.Count < 2) throw new ArgumentException("A league needs at least two clubs.", nameof(clubIds));
            if (clubIds.Count % 2 != 0) throw new ArgumentException("The league must have an even number of clubs.", nameof(clubIds));

            var uniqueIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < clubIds.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(clubIds[i]))
                    throw new ArgumentException("Club ids cannot be empty.", nameof(clubIds));
                if (!uniqueIds.Add(clubIds[i]))
                    throw new ArgumentException("Club ids must be unique.", nameof(clubIds));
            }

            var rotation = new List<string>(clubIds);
            var firstLeg = new List<LeagueFixture>();
            int clubCount = rotation.Count;
            int rounds = clubCount - 1;
            int matchesPerRound = clubCount / 2;

            for (int round = 1; round <= rounds; round++)
            {
                for (int match = 0; match < matchesPerRound; match++)
                {
                    string home = rotation[match];
                    string away = rotation[clubCount - 1 - match];

                    // Alternate the fixed team's home advantage to avoid a systematic bias.
                    if ((round + match) % 2 == 0)
                    {
                        string swap = home;
                        home = away;
                        away = swap;
                    }

                    firstLeg.Add(new LeagueFixture(round, round, home, away, false));
                }

                // Keep the first club fixed and rotate the remaining clubs by one position.
                string last = rotation[clubCount - 1];
                for (int i = clubCount - 1; i > 1; i--)
                    rotation[i] = rotation[i - 1];
                rotation[1] = last;
            }

            var complete = new List<LeagueFixture>(firstLeg.Count * 2);
            complete.AddRange(firstLeg);
            foreach (var fixture in firstLeg)
            {
                complete.Add(new LeagueFixture(
                    fixture.Round + rounds,
                    fixture.Matchday + rounds,
                    fixture.AwayClubId,
                    fixture.HomeClubId,
                    true));
            }

            return complete.AsReadOnly();
        }
    }
}