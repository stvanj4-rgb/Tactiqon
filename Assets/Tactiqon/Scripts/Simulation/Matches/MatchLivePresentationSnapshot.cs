using System.Collections.Generic;
namespace Tactiqon.Simulation.Matches
{
    /// <summary>Single read-only package for the match HUD, pitch renderer and commentary timeline.</summary>
    public sealed class MatchLivePresentationSnapshot
    {
        public MatchLiveStateSnapshot Match { get; }
        public MatchPitchFrame Pitch { get; }
        public MatchMomentumReport Momentum { get; }
        public IReadOnlyList<MatchTimelineEntry> Timeline { get; }
        public MatchLivePresentationSnapshot(MatchLiveStateSnapshot match,MatchPitchFrame pitch,
            MatchMomentumReport momentum,IReadOnlyList<MatchTimelineEntry> timeline)
        { Match=match; Pitch=pitch; Momentum=momentum; Timeline=timeline; }
    }
}