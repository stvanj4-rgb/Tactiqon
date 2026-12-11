using System;
using System.Collections.Generic;

namespace Tactiqon.Domain
{
    [Serializable]
    public sealed class Club
    {
        public string Id;
        public string Name;
        public string CountryId;
        public string LeagueId;
        public long Balance;
        public int Reputation;
        public List<Footballer> FirstTeam = new List<Footballer>();

        public Club(string id, string name, string countryId, string leagueId, long startingBalance, int reputation)
        {
            Id = id;
            Name = name;
            CountryId = countryId;
            LeagueId = leagueId;
            Balance = startingBalance;
            Reputation = reputation;
        }
    }
}