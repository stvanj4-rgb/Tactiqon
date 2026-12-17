using System;
using Tactiqon.Application.Competitions;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain;

namespace Tactiqon.Application.Career
{
    /// <summary>Coordinates the authoritative transition from one completed career season to the next.</summary>
    public sealed class CareerSeasonTransitionProcessor
    {
        private readonly WorldSeasonProcessor _worldSeasonProcessor;

        public CareerSeasonTransitionProcessor(WorldSeasonProcessor worldSeasonProcessor = null)
        {
            _worldSeasonProcessor = worldSeasonProcessor ?? new WorldSeasonProcessor();
        }

        public CareerSeasonTransitionResult CompleteSeason(CareerState career,
            GeneratedFootballWorld world, WorldCompetitionManager competitions, int seed)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (competitions == null) throw new ArgumentNullException(nameof(competitions));
            if (career.SeasonNumber != competitions.SeasonNumber)
                throw new InvalidOperationException("Career and competition season numbers do not match.");
            if (world.IsSeasonProcessed(career.SeasonNumber))
                throw new InvalidOperationException("The current world season has already been processed.");

            // Validate every competition and reserve movement before player development
            // or league membership is mutated.
            competitions.ValidateCanFinalizeSeason();
            int completedSeason = career.SeasonNumber;
            WorldSeasonReport playerProgression = _worldSeasonProcessor.ProcessSeason(
                world, completedSeason, seed);
            LeagueMovementReport seniorMovement = competitions.FinalizeSeason();
            LeagueMovementReport reserveMovement = competitions.LastBTeamMovementReport;

            int nextSeasonStartYear = career.CurrentDate.Month >= 7
                ? career.CurrentDate.Year + 1
                : career.CurrentDate.Year;
            DateTime nextSeasonStartDate = new DateTime(nextSeasonStartYear, 7, 1);
            // Commercial contracts are part of the season lifecycle too. Renew
            // expired sponsors before the next season starts so recurring income
            // does not disappear permanently after the first contract year.
            foreach (var club in world.Clubs.Values)
                club.Commercial.RenewExpiredSponsorships(nextSeasonStartDate);

            var nextCompetitions = new WorldCompetitionManager(world, completedSeason + 1);
            career.BeginNextSeason(nextSeasonStartDate);

            return new CareerSeasonTransitionResult(completedSeason, nextSeasonStartDate,
                playerProgression, seniorMovement, reserveMovement, nextCompetitions);
        }
    }

    public sealed class CareerSeasonTransitionResult
    {
        public int CompletedSeasonNumber { get; }
        public DateTime NextSeasonStartDate { get; }
        public WorldSeasonReport PlayerProgression { get; }
        public LeagueMovementReport SeniorMovement { get; }
        public LeagueMovementReport ReserveMovement { get; }
        public WorldCompetitionManager NextCompetitions { get; }

        internal CareerSeasonTransitionResult(int completedSeasonNumber, DateTime nextSeasonStartDate,
            WorldSeasonReport playerProgression, LeagueMovementReport seniorMovement,
            LeagueMovementReport reserveMovement, WorldCompetitionManager nextCompetitions)
        {
            CompletedSeasonNumber = completedSeasonNumber;
            NextSeasonStartDate = nextSeasonStartDate;
            PlayerProgression = playerProgression ?? throw new ArgumentNullException(nameof(playerProgression));
            SeniorMovement = seniorMovement ?? throw new ArgumentNullException(nameof(seniorMovement));
            ReserveMovement = reserveMovement ?? throw new ArgumentNullException(nameof(reserveMovement));
            NextCompetitions = nextCompetitions ?? throw new ArgumentNullException(nameof(nextCompetitions));
        }
    }
}
