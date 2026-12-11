namespace Tactiqon.Simulation.Matches
{
    /// <summary>Presentation-only player position; it never changes match simulation state.</summary>
    public sealed class MatchPitchPlayerState
    {
        public string PlayerId { get; }
        public string PlayerName { get; }
        public bool IsHome { get; }
        public bool IsOnPitch { get; }
        public MatchPitchPoint Position { get; }
        public MatchPlayerRole Role { get; }
        public MatchPlayerFocus Focus { get; }
        public MatchPitchPlayerState(string id, string name, bool home, bool onPitch,
            MatchPitchPoint position, MatchPlayerRole role, MatchPlayerFocus focus)
        { PlayerId=id; PlayerName=name; IsHome=home; IsOnPitch=onPitch; Position=position; Role=role; Focus=focus; }
    }
}