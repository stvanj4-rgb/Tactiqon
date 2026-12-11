namespace Tactiqon.Presentation.UI
{
    /// <summary>
    /// Read-only presentation contract. The career/application layer can provide live values
    /// without coupling the UI Toolkit views to simulation internals.
    /// </summary>
    public interface ITactiqonUiDataSource
    {
        string ClubName { get; }
        string CompetitionName { get; }
        string SeasonLabel { get; }
        string NextOpponent { get; }
        string NextMatchLabel { get; }
        long ClubBalance { get; }
        int LeaguePosition { get; }
        int LeaguePoints { get; }
    }

    /// <summary>Clearly-labelled fallback data used only until a career is connected.</summary>
    public sealed class TactiqonPreviewDataSource : ITactiqonUiDataSource
    {
        public string ClubName => "Tactiqon FC";
        public string CompetitionName => "Alsvik Liga";
        public string SeasonLabel => "Sezóna 2026/27";
        public string NextOpponent => "Rival FC";
        public string NextMatchLabel => "Sobota • 18:00";
        public long ClubBalance => 12450000;
        public int LeaguePosition => 4;
        public int LeaguePoints => 28;
    }
}