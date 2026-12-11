using System.Collections.Generic;
namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchDebrief
    {
        public MatchTeamMatchReport Home { get; }
        public MatchTeamMatchReport Away { get; }
        public MatchMomentumReport Momentum { get; }
        public MatchPostMatchReport Summary { get; }
        public IReadOnlyList<MatchTimelineEntry> Timeline { get; }
        public MatchDebrief(MatchTeamMatchReport home,MatchTeamMatchReport away,
            MatchMomentumReport momentum,MatchPostMatchReport summary,IReadOnlyList<MatchTimelineEntry> timeline)
        { Home=home; Away=away; Momentum=momentum; Summary=summary; Timeline=timeline; }
    }
}