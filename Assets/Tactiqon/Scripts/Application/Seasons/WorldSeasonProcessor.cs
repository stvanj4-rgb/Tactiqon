using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Simulation.Players;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Advances every club in the generated world exactly once per season.</summary>
    public sealed class WorldSeasonProcessor
    {
        public WorldSeasonReport ProcessSeason(GeneratedFootballWorld world, int seasonNumber, int seed,
            IReadOnlyDictionary<string, PlayerSeasonUsage> usageByPlayer = null)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            if (world.IsSeasonProcessed(seasonNumber))
                throw new InvalidOperationException("This world season has already been processed.");

            var reports = new List<ClubSeasonReport>();
            // Only free agents who were already unattached at the start of this season
            // receive the free-agent development pass. Players released by clubs below
            // begin their unattached season next year, not twice in the same transition.
            List<Player> freeAgentsAtSeasonStart = world.FreeAgents.Values
                .OrderBy(player => player.Id, StringComparer.Ordinal).ToList();
            // Keep academy names unique across clubs and seasons, including retired players.
            var usedPlayerNames = new HashSet<string>(
                world.Players.Values.Concat(world.RetiredPlayers.Values)
                    .Select(player => player.FullName), StringComparer.Ordinal);
            foreach (Club club in world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                ClubSeasonReport report = ClubSeasonProcessor.Process(
                    club, seasonNumber, seed, usageByPlayer, usedPlayerNames);
                reports.Add(report);
                foreach (Player player in report.RetiredPlayers) world.ArchiveRetiredPlayer(player);
                foreach (Player player in report.ReleasedPlayers) world.RegisterFreeAgent(player);
                foreach (Player player in report.NewAcademyPlayers) world.RegisterAcademyPlayer(player);
            }

            int freeAgentsDeveloped = 0;
            int freeAgentsRetired = 0;
            foreach (Player player in freeAgentsAtSeasonStart)
            {
                // A free agent may have been signed or archived by another system before
                // this pass. Never develop a player who is no longer in the free-agent pool.
                if (!world.FreeAgents.TryGetValue(player.Id, out Player current) ||
                    !ReferenceEquals(current, player) || !player.IsActive)
                    continue;

                if (player.Age >= 45)
                {
                    player.Retire();
                    world.ArchiveRetiredPlayer(player);
                    freeAgentsRetired++;
                    continue;
                }

                int previousAge = player.Age;
                int previousOverallRating = player.OverallRating;
                PlayerAttributes previousAttributes = player.Attributes;
                PlayerMentalAttributes previousMentalAttributes = player.MentalAttributes.Clone();
                PlayerTrainingFocus trainingFocus = player.DevelopmentProfile.TrainingFocus;
                PlayerDevelopmentEngine.AdvanceSeason(player, 0, 45);
                player.RecordSeasonDevelopment(seasonNumber, previousAge, previousOverallRating,
                    trainingFocus, previousAttributes, previousMentalAttributes);
                freeAgentsDeveloped++;
                if (PlayerRetirementEngine.ShouldRetire(player, seasonNumber))
                {
                    player.Retire();
                    world.ArchiveRetiredPlayer(player);
                    freeAgentsRetired++;
                }
            }

            world.MarkSeasonProcessed(seasonNumber);
            return new WorldSeasonReport(seasonNumber, reports, freeAgentsDeveloped, freeAgentsRetired);
        }
    }
}