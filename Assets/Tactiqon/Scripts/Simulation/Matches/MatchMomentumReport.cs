namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchMomentumReport
    {
        public int HomeMomentum { get; }
        public int AwayMomentum { get; }
        public string Advantage { get; }
        public string Explanation { get; }
        public MatchMomentumReport(int home,int away,string explanation)
        {
            HomeMomentum=Clamp(home); AwayMomentum=Clamp(away);
            Advantage=HomeMomentum>AwayMomentum?"Home":AwayMomentum>HomeMomentum?"Away":"Balanced";
            Explanation=explanation??string.Empty;
        }
        private static int Clamp(int v)=>v<0?0:v>100?100:v;
    }
}