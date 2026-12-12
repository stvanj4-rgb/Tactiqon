using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Immutable render frame for the top-down 2D match view.</summary>
    public sealed class MatchPitchFrame
    {
        public int Minute { get; }
        public MatchPitchPoint Ball { get; }
        public IReadOnlyList<MatchPitchPlayerState> Players { get; }
        public string HighlightedPlayerId { get; }
        public MatchEventType? HighlightedEvent { get; }
        public int? HighlightedEventMinute { get; }

        public MatchPitchFrame(int minute, MatchPitchPoint ball, IEnumerable<MatchPitchPlayerState> players,
            string highlightedPlayerId = null, MatchEventType? highlightedEvent = null,
            int? highlightedEventMinute = null)
        {
            Minute = minute < 0 ? 0 : minute > 90 ? 90 : minute;
            Ball = ball;
            Players = (players ?? Enumerable.Empty<MatchPitchPlayerState>()).ToList().AsReadOnly();
            HighlightedPlayerId = highlightedPlayerId;
            HighlightedEvent = highlightedEvent;
            HighlightedEventMinute = highlightedEventMinute;
        }
    }
}