namespace Tactiqon.Domain.Competitions
{
    /// <summary>Approved league sizes and resulting match counts for Tactiqon.</summary>
    public static class LeagueFormat
    {
        public static int GetClubCount(int tier)
        {
            switch (tier)
            {
                case 1: return 16;
                case 2: return 16;
                case 3: return 14;
                case 4: return 12;
                case 5: return 10;
                default: throw new System.ArgumentOutOfRangeException(nameof(tier), "League tier must be from 1 to 5.");
            }
        }

        public static int GetMatchesPerClub(int tier)
        {
            return (GetClubCount(tier) - 1) * 2;
        }
    }
}