using System.Collections.Generic;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;

namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchSquadRecommendation
    {
        public IReadOnlyList<Player> StartingEleven { get; }
        public IReadOnlyList<Player> Bench { get; }
        public IReadOnlyDictionary<string, int> PlayerSuitability { get; }
        public MatchFormation Formation { get; }
        public ClubTeamType Team { get; }

        internal MatchSquadRecommendation(List<Player> starters, List<Player> bench,
            Dictionary<string, int> suitability, MatchFormation formation, ClubTeamType team)
        {
            StartingEleven = starters.AsReadOnly();
            Bench = bench.AsReadOnly();
            PlayerSuitability = new Dictionary<string, int>(suitability);
            Formation = formation;
            Team = team;
        }
    }
}
