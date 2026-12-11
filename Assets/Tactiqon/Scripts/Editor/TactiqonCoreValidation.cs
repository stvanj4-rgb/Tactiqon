#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Application.Competitions;
using Tactiqon.Domain;
using Tactiqon.Domain.Competitions;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Matches;
using UnityEditor;
using UnityEngine;

namespace Tactiqon.Editor
{
    /// <summary>Lightweight in-editor checks for the core football domain.</summary>
    internal static class TactiqonCoreValidation
    {
        [MenuItem("Tactiqon/Run Core Validation")]
        private static void Run()
        {
            try
            {
                ValidateWorldStructure();
                ValidateGeneratedWorld();
                ValidateLeagueFormatsAndSchedules();
                ValidateLeagueTablePoints();
                ValidateSeasonSimulationAndTable();
                ValidatePlayerCareerStatistics();
                Debug.Log("[Tactiqon] Core validation passed. World generation, league schedules, match flow, tables and player career statistics are consistent.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[Tactiqon] Core validation failed: " + exception.Message);
                Debug.LogException(exception);
            }
        }

        private static void ValidateWorldStructure()
        {
            FootballWorld world = FootballWorld.CreateInitialStructure();
            Require(world.Countries.Count == 5, "The world must contain exactly five countries.");

            var expectedCountryIds = new HashSet<string>
            {
                "valtorra", "castelia", "germinie", "marevia", "lutavsko"
            };

            foreach (FootballCountry country in world.Countries)
            {
                Require(expectedCountryIds.Contains(country.Id), "Unexpected country id: " + country.Id);
                Require(country.Leagues.Count == 5, country.Name + " must contain five league tiers.");
                Require(country.Leagues[0].Tier == 1, "The top division must be tier one.");
                Require(country.Leagues[0].Name == (country.Id == "valtorra" ? "Alsvik Liga" : "1. Liga"),
                    "Unexpected top-division name for " + country.Name + ".");
            }
        }

        private static void ValidateGeneratedWorld()
        {
            GeneratedFootballWorld generated = FootballWorldGenerator.Generate(20261211);
            Require(generated.ClubCount == 340, "The generated world must contain exactly 340 clubs.");
            Require(generated.PlayerCount == 8500, "The generated world must contain 8,500 first-team players.");

            int totalLeaguePlaces = 0;
            foreach (FootballCountry country in generated.World.Countries)
            {
                Require(country.Leagues.Count == 5, country.Name + " must have five league tiers.");
                foreach (LeagueDefinition league in country.Leagues)
                {
                    int expectedCount = LeagueFormat.GetClubCount(league.Tier);
                    Require(league.ClubIds.Count == expectedCount,
                        league.Name + " has an incorrect number of clubs.");
                    totalLeaguePlaces += league.ClubIds.Count;

                    foreach (string clubId in league.ClubIds)
                    {
                        Require(generated.TryGetClub(clubId, out var club), "A league references a missing club: " + clubId);
                        Require(club.Squad.Count == 25, club.Name + " must start with 25 first-team players.");
                        Require(club.CountryId == country.Id, club.Name + " is assigned to the wrong country.");
                        foreach (Player player in club.Squad)
                        {
                            Require(player.Attributes.Pace >= 1 && player.Attributes.Pace <= 100,
                                "Player attributes must remain within the 1-100 range.");
                            Require(player.CareerHistory != null, "Every player must have career history storage.");
                        }
                    }
                }
            }

            Require(totalLeaguePlaces == 340, "The world league structure must contain 340 club places.");

            GeneratedFootballWorld repeated = FootballWorldGenerator.Generate(20261211);
            Require(repeated.ClubCount == generated.ClubCount && repeated.PlayerCount == generated.PlayerCount,
                "The same world-generation seed must produce the same world size.");
            Require(repeated.Clubs["valtorra_t1_c01"].Name == generated.Clubs["valtorra_t1_c01"].Name,
                "The same seed must produce stable club identities and names.");
        }

        private static void ValidateLeagueTablePoints()
        {
            var table = new LeagueTable();
            table.AddClub("table_a");
            table.AddClub("table_b");
            table.AddClub("table_c");
            table.RecordMatch("table_a", "table_b", 2, 0);
            table.RecordMatch("table_b", "table_c", 1, 1);

            IReadOnlyList<LeagueTableEntry> standings = table.Standings;
            LeagueTableEntry homeWinner = standings.Single(entry => entry.ClubId == "table_a");
            LeagueTableEntry awayDraw = standings.Single(entry => entry.ClubId == "table_b");
            LeagueTableEntry otherDraw = standings.Single(entry => entry.ClubId == "table_c");

            Require(homeWinner.Points == 3, "A league win must award three points.");
            Require(awayDraw.Points == 1, "A league draw must award one point.");
            Require(otherDraw.Points == 1, "A club with one draw must receive one point.");
            Require(standings[1].ClubId == "table_c" && standings[2].ClubId == "table_b",
                "Equal points must be ordered by goal difference before goals scored.");
        }

        private static void ValidateLeagueFormatsAndSchedules()
        {
            int[] expectedClubs = { 16, 16, 14, 12, 10 };
            int[] expectedMatches = { 30, 30, 26, 22, 18 };

            for (int tier = 1; tier <= 5; tier++)
            {
                int count = LeagueFormat.GetClubCount(tier);
                Require(count == expectedClubs[tier - 1], "Incorrect club count for tier " + tier + ".");
                Require(LeagueFormat.GetMatchesPerClub(tier) == expectedMatches[tier - 1],
                    "Incorrect matches-per-club count for tier " + tier + ".");

                var clubIds = Enumerable.Range(1, count).Select(i => "T" + tier + "_C" + i).ToList();
                IReadOnlyList<LeagueFixture> fixtures = LeagueScheduleGenerator.CreateDoubleRoundRobin(clubIds);
                Require(fixtures.Count == count * (count - 1), "Incorrect fixture count for tier " + tier + ".");

                int rounds = count * 2 - 2;
                for (int round = 1; round <= rounds; round++)
                {
                    List<LeagueFixture> roundFixtures = fixtures.Where(fixture => fixture.Round == round).ToList();
                    Require(roundFixtures.Count == count / 2, "Incorrect number of fixtures in round " + round + ".");
                    var participatingClubs = new HashSet<string>();
                    foreach (LeagueFixture fixture in roundFixtures)
                    {
                        Require(participatingClubs.Add(fixture.HomeClubId), "A club appears twice in round " + round + ".");
                        Require(participatingClubs.Add(fixture.AwayClubId), "A club appears twice in round " + round + ".");
                    }
                    Require(participatingClubs.Count == count, "A club is missing from round " + round + ".");
                }

                var pairings = new Dictionary<string, List<LeagueFixture>>();
                foreach (LeagueFixture fixture in fixtures)
                {
                    string key = string.CompareOrdinal(fixture.HomeClubId, fixture.AwayClubId) < 0
                        ? fixture.HomeClubId + "|" + fixture.AwayClubId
                        : fixture.AwayClubId + "|" + fixture.HomeClubId;
                    if (!pairings.ContainsKey(key)) pairings.Add(key, new List<LeagueFixture>());
                    pairings[key].Add(fixture);
                }

                Require(pairings.Count == count * (count - 1) / 2, "Incorrect unique pairings in tier " + tier + ".");
                foreach (List<LeagueFixture> pairing in pairings.Values)
                {
                    Require(pairing.Count == 2, "Every pairing must be played exactly twice.");
                    Require(pairing[0].HomeClubId == pairing[1].AwayClubId &&
                            pairing[0].AwayClubId == pairing[1].HomeClubId,
                        "Each pairing must have one home and one away match.");
                }
            }
        }

        private static void ValidateSeasonSimulationAndTable()
        {
            var clubs = new List<string> { "club_a", "club_b", "club_c", "club_d" };
            var season = new LeagueSeason("validation_league", clubs);
            MatchResult result = season.PlayFixture(0, new MatchSimulationSettings(12345, 1.0, 1.0));

            Require(result != null, "The match simulator did not return a result.");
            Require(result.HomeGoals >= 0 && result.AwayGoals >= 0, "A match result cannot contain negative goals.");
            Require(season.IsFixturePlayed(0), "The played fixture was not marked as completed.");
            Require(season.Table.Standings.Sum(row => row.Played) == 2,
                "A completed fixture must add one appearance to both clubs.");

            bool duplicateRejected = false;
            try
            {
                season.PlayFixture(0, new MatchSimulationSettings(12345, 1.0, 1.0));
            }
            catch (InvalidOperationException)
            {
                duplicateRejected = true;
            }
            Require(duplicateRejected, "A completed fixture must not be playable twice.");
        }

        private static void ValidatePlayerCareerStatistics()
        {
            var history = new PlayerCareerHistory();
            history.RecordMatch(1, new PlayerMatchContribution(90, 1, 1, 0, 0, true, 8.2m));
            history.RecordMatch(1, new PlayerMatchContribution(30, 0, 0, 1, 0, false, 6.4m));
            history.RecordMatch(2, new PlayerMatchContribution(90, 2, 0, 0, 0, false, 9.0m));

            Require(history.MatchesPlayed == 3, "Career appearances were not accumulated correctly.");
            Require(history.Goals == 3, "Career goals were not accumulated correctly.");
            Require(history.Assists == 1, "Career assists were not accumulated correctly.");
            Require(history.YellowCards == 1, "Career cards were not accumulated correctly.");
            Require(history.CleanSheets == 1, "Career clean sheets were not accumulated correctly.");
            Require(history.Seasons.Count == 2, "Season-by-season history was not preserved.");
            Require(history.AverageRating > 0m, "Career average rating was not calculated.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
