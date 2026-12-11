using System;

namespace Tactiqon.Domain.Competitions
{
    /// <summary>One scheduled league match. Round numbers start at one.</summary>
    public sealed class LeagueFixture
    {
        public int Round { get; }
        public int Matchday { get; }
        public string HomeClubId { get; }
        public string AwayClubId { get; }
        public bool IsReturnLeg { get; }

        public LeagueFixture(int round, int matchday, string homeClubId, string awayClubId, bool isReturnLeg)
        {
            if (round < 1) throw new ArgumentOutOfRangeException(nameof(round));
            if (matchday < 1) throw new ArgumentOutOfRangeException(nameof(matchday));
            if (string.IsNullOrWhiteSpace(homeClubId)) throw new ArgumentException("Home club id is required.", nameof(homeClubId));
            if (string.IsNullOrWhiteSpace(awayClubId)) throw new ArgumentException("Away club id is required.", nameof(awayClubId));
            if (homeClubId == awayClubId) throw new ArgumentException("A club cannot play against itself.");
            Round = round;
            Matchday = matchday;
            HomeClubId = homeClubId;
            AwayClubId = awayClubId;
            IsReturnLeg = isReturnLeg;
        }
    }
}