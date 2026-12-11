namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchPlayerMatchReport
    {
        public string PlayerId { get; }
        public string PlayerName { get; }
        public int Minutes { get; }
        public int Goals { get; }
        public int Assists { get; }
        public int Shots { get; }
        public int KeyPasses { get; }
        public int Tackles { get; }
        public int Saves { get; }
        public int Cards { get; }
        public decimal Rating { get; }
        public string Summary { get; }
        public MatchPlayerMatchReport(MatchPlayerPerformance p)
        {
            PlayerId=p.Player.Id; PlayerName=p.Player.FullName; Minutes=p.MinutesPlayed;
            Goals=p.Goals; Assists=p.Assists; Shots=p.Shots; KeyPasses=p.KeyPasses;
            Tackles=p.Tackles; Saves=p.Saves; Cards=p.YellowCards+p.RedCards; Rating=p.Rating;
            Summary=BuildSummary(p);
        }
        private static string BuildSummary(MatchPlayerPerformance p)
        {
            if(p.MinutesPlayed==0)return "Unused substitute.";
            if(p.Goals>0)return p.Goals+" goal(s)"+(p.Assists>0?", "+p.Assists+" assist(s)":".");
            if(p.Saves>=3)return "Important goalkeeping contribution.";
            if(p.KeyPasses>=3)return "Creative influence in attack.";
            if(p.Tackles>=4)return "Strong defensive contribution.";
            if(p.RedCards>0)return "Sent off during the match.";
            return "Completed "+p.MinutesPlayed+" minutes.";
        }
    }
}