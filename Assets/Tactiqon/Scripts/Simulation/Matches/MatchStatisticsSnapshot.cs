namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchStatisticsSnapshot
    {
        public int Minute { get; }
        public int HomeGoals { get; }
        public int AwayGoals { get; }
        public MatchTeamStatistics Home { get; }
        public MatchTeamStatistics Away { get; }
        public int TotalShots => Home.Shots + Away.Shots;
        public int TotalShotsOnTarget => Home.ShotsOnTarget + Away.ShotsOnTarget;
        public int TotalCorners => Home.Corners + Away.Corners;
        public int TotalFouls => Home.Fouls + Away.Fouls;
        public int TotalSaves => Home.Saves + Away.Saves;
        public int TotalPassesAttempted => Home.PassesAttempted + Away.PassesAttempted;
        public int TotalPassesCompleted => Home.PassesCompleted + Away.PassesCompleted;
        public int TotalYellowCards => Home.YellowCards + Away.YellowCards;
        public int TotalRedCards => Home.RedCards + Away.RedCards;
        public MatchStatisticsSnapshot(int minute, int homeGoals, int awayGoals, MatchTeamStatistics home, MatchTeamStatistics away)
        {
            if (home == null || away == null) throw new System.ArgumentNullException("Both team statistics are required.");
            Minute = minute < 0 ? 0 : minute > 90 ? 90 : minute;
            HomeGoals = homeGoals; AwayGoals = awayGoals; Home = home; Away = away;
        }
    }
}