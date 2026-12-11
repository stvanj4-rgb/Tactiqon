using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Runs development, retirement, age-group progression and annual youth intake for one club.</summary>
    public static class ClubSeasonProcessor
    {
        public static ClubSeasonReport Process(Club club, int seasonNumber, int seed,
            IReadOnlyDictionary<string, PlayerSeasonUsage> usageByPlayer = null)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));

            var retired = new List<Player>();
            var releasedPlayers = new List<Player>();
            int developed = 0;
            int promoted = 0;
            int released = 0;
            List<Player> rosterSnapshot = club.Squads.GetAllPlayers().ToList();

            foreach (Player player in rosterSnapshot)
            {
                if (!player.IsActive) continue;
                ClubTeamType team;
                if (!club.Squads.TryGetTeam(player.Id, out team)) continue;

                // Players who have reached the exceptional upper career age retire before ageing again.
                if (PlayerRetirementEngine.ShouldRetire(player, seasonNumber))
                {
                    player.Retire();
                    club.Squads.RemovePlayer(player.Id);
                    retired.Add(player);
                    continue;
                }

                PlayerSeasonUsage usage;
                if (usageByPlayer != null && usageByPlayer.TryGetValue(player.Id, out usage))
                {
                    // Explicit user/competition usage overrides the AI baseline.
                }
                else
                {
                    usage = DefaultUsage(team);
                }

                PlayerDevelopmentEngine.AdvanceSeason(player, usage.MinutesPlayed, usage.TrainingQuality);
                developed++;

                if (PlayerRetirementEngine.ShouldRetire(player, seasonNumber))
                {
                    player.Retire();
                    club.Squads.RemovePlayer(player.Id);
                    retired.Add(player);
                    continue;
                }

                if (AcademyProgressionPolicy.Apply(club, player, team))
                {
                    if (club.Squads.TryGetTeam(player.Id, out _))
                        promoted++;
                    else
                    {
                        released++;
                        releasedPlayers.Add(player);
                    }
                }
            }

            int cohortSeed = StableSeed(seed, club.Id, seasonNumber);
            IReadOnlyList<Player> cohort = AcademySeasonGenerator.GenerateCohort(club.Id, seasonNumber, 6, cohortSeed);
            var added = new List<Player>();
            foreach (Player youth in cohort)
            {
                ClubTeamType destination = youth.Age <= 15 ? ClubTeamType.U15 : ClubTeamType.U19;
                if (club.Squads.GetPlayers(destination).Count >= 25) continue;
                club.Squads.AddPlayer(destination, youth);
                added.Add(youth);
            }

            return new ClubSeasonReport(club.Id, developed, promoted, released, retired, releasedPlayers, added);
        }

        private static PlayerSeasonUsage DefaultUsage(ClubTeamType team)
        {
            switch (team)
            {
                case ClubTeamType.FirstTeam: return new PlayerSeasonUsage(1800, 68);
                case ClubTeamType.BTeam: return new PlayerSeasonUsage(1350, 70);
                case ClubTeamType.U19: return new PlayerSeasonUsage(900, 74);
                default: return new PlayerSeasonUsage(600, 72);
            }
        }

        private static int StableSeed(int seed, string clubId, int seasonNumber)
        {
            unchecked
            {
                int hash = seed;
                for (int i = 0; i < clubId.Length; i++) hash = hash * 31 + clubId[i];
                hash = hash * 31 + seasonNumber;
                return hash & 0x7fffffff;
            }
        }
    }
}