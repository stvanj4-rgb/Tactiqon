namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchTeamStatistics
    {
        public string TeamId { get; }
        public int Goals { get; }
        public int Shots { get; }
        public int ShotsOnTarget { get; }
        public int Possession { get; }
        public int Corners { get; }
        public int Fouls { get; }
        public int PassesAttempted { get; }
        public int PassesCompleted { get; }
        public int YellowCards { get; }
        public int RedCards { get; }
        public int Saves { get; }

        internal MatchTeamStatistics(string teamId, int goals, int shots, int onTarget,
            int possession, int corners, int fouls, int passes, int completed, int yellow, int red, int saves)
        {
            TeamId = teamId; Goals = goals; Shots = shots; ShotsOnTarget = onTarget;
            Possession = possession; Corners = corners; Fouls = fouls;
            PassesAttempted = passes; PassesCompleted = completed;
            YellowCards = yellow; RedCards = red; Saves = saves;
        }
    }
}