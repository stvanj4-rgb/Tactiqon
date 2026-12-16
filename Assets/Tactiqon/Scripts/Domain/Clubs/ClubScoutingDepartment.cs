using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;

namespace Tactiqon.Domain.Clubs
{
    public sealed class ClubScoutingDepartment
    {
        private readonly Dictionary<string, ScoutingReport> _reports =
            new Dictionary<string, ScoutingReport>(StringComparer.Ordinal);
        private readonly ClubStaffDepartment _staff;

        public ClubScoutingDepartment(ClubStaffDepartment staff)
        {
            _staff = staff ?? throw new ArgumentNullException(nameof(staff));
        }

        public IReadOnlyCollection<ScoutingReport> Reports => _reports.Values.ToList().AsReadOnly();

        public ScoutingReport Scout(Player player, ClubStaffMember scout, DateTime date)
        {
            if (player == null || scout == null)
                throw new ArgumentNullException(player == null ? nameof(player) : nameof(scout));
            if (scout.Role != StaffRole.Scout ||
                !_staff.Members.Any(member => string.Equals(member.Id, scout.Id, StringComparison.Ordinal)))
                throw new InvalidOperationException("Only a scout employed by this club can create scouting reports.");

            PlayerAttributes attributes = player.Attributes;
            int currentAbility = Average(attributes.Pace, attributes.Shooting, attributes.Passing,
                attributes.Technique, attributes.Defending, attributes.Physical, attributes.Stamina);
            PlayerDevelopmentProfile profile = player.DevelopmentProfile;
            int estimatedPotential = Average(profile.PacePotential, profile.ShootingPotential,
                profile.PassingPotential, profile.TechniquePotential, profile.DefendingPotential,
                profile.PhysicalPotential, profile.StaminaPotential);
            int developmentProjection = Clamp(estimatedPotential - currentAbility, 1, 100);

            // Higher-quality scouts produce narrower ranges; lower-quality scouts expose more uncertainty.
            // Experience improves judgement beyond raw scouting ability, with diminishing returns.
            int experienceBonus = Math.Min(6, scout.ExperienceYears / 5);
            int uncertainty = Math.Max(2, 26 - (scout.Quality * 24 / 100) - experienceBonus);
            // Analysts independently review scouting data and reduce uncertainty without replacing scout expertise.
            ClubStaffMember analyst = _staff.Best(StaffRole.Analyst);
            if (analyst != null) uncertainty = Math.Max(1, uncertainty - (analyst.Quality / 15));
            PlayerCareerHistory history = player.CareerHistory;
            var report = new ScoutingReport(player.Id, player.FullName, player.PrimaryPosition, date,
                Clamp(currentAbility - uncertainty, 1, 100),
                Clamp(currentAbility + uncertainty, 1, 100),
                Clamp(developmentProjection - uncertainty, 1, 100),
                Clamp(developmentProjection + uncertainty, 1, 100),
                scout.Id, scout.Quality, analyst?.Quality ?? 0, currentAbility, estimatedPotential,
                history.MatchesPlayed, history.Goals, history.Assists, history.Shots,
                history.KeyPasses, history.Tackles, history.AverageRating,
                history.RecentFormRating, history.RecentFormMatchCount);

            _reports[player.Id] = report;
            return report;
        }

        public bool TryGetReport(string playerId, out ScoutingReport report)
        {
            return _reports.TryGetValue(playerId, out report);
        }

        internal void RestoreReport(ScoutingReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            // Reports are historical records; their scout may since have left the club.
            if (_reports.ContainsKey(report.PlayerId))
                throw new InvalidOperationException("Saved scouting reports contain duplicate player IDs.");
            _reports.Add(report.PlayerId, report);
        }

        private static int Average(params int[] values) =>
            (int)Math.Round(values.Average(), MidpointRounding.AwayFromZero);

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;
    }

    public sealed class ScoutingReport
    {
        public string PlayerId { get; }
        public string PlayerName { get; }
        public string Position { get; }
        public DateTime ReportDate { get; }
        public int EstimatedAbilityMin { get; }
        public int EstimatedAbilityMax { get; }
        public int EstimatedDevelopmentMin { get; }
        public int EstimatedDevelopmentMax { get; }
        public string ScoutId { get; }
        public int ScoutQuality { get; }
        public int AnalystQuality { get; }
        public int CareerAppearances { get; }
        public int CareerGoals { get; }
        public int CareerAssists { get; }
        public int CareerShots { get; }
        public int CareerKeyPasses { get; }
        public int CareerTackles { get; }
        public decimal CareerAverageRating { get; }
        public decimal RecentFormRating { get; }
        public int RecentFormMatchCount { get; }
        public int CareerGoalContributions => CareerGoals + CareerAssists;
        // Exact observations are reserved for internal valuation and save logic.
        // Gameplay-facing consumers should use the uncertainty ranges above.
        internal int ScoutObservedAbility { get; }
        internal int ScoutObservedPotential { get; }

        /// <summary>Uncertainty added as a report ages; estimates widen by one point per 30 days, up to 20 points.</summary>
        public int GetAgeUncertainty(DateTime valuationDate)
        {
            if (valuationDate.Date < ReportDate)
                throw new ArgumentException("A scouting report cannot be evaluated before it was created.", nameof(valuationDate));
            int ageDays = (valuationDate.Date - ReportDate).Days;
            return Math.Min(20, ageDays / 30);
        }

        /// <summary>Returns the current lower ability estimate after accounting for report age.</summary>
        public int GetCurrentEstimatedAbilityMin(DateTime valuationDate) =>
            Clamp(EstimatedAbilityMin - GetAgeUncertainty(valuationDate), 1, 100);

        /// <summary>Returns the current upper ability estimate after accounting for report age.</summary>
        public int GetCurrentEstimatedAbilityMax(DateTime valuationDate) =>
            Clamp(EstimatedAbilityMax + GetAgeUncertainty(valuationDate), 1, 100);

        /// <summary>Returns the current lower development estimate after accounting for report age.</summary>
        public int GetCurrentEstimatedDevelopmentMin(DateTime valuationDate) =>
            Clamp(EstimatedDevelopmentMin - GetAgeUncertainty(valuationDate), 1, 100);

        /// <summary>Returns the current upper development estimate after accounting for report age.</summary>
        public int GetCurrentEstimatedDevelopmentMax(DateTime valuationDate) =>
            Clamp(EstimatedDevelopmentMax + GetAgeUncertainty(valuationDate), 1, 100);

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;

        internal ScoutingReport(string playerId, string playerName, string position, DateTime date,
            int abilityMin, int abilityMax, int developmentMin, int developmentMax,
            string scoutId, int quality, int analystQuality, int observedAbility, int observedPotential,
            int careerAppearances = 0, int careerGoals = 0, int careerAssists = 0,
            int careerShots = 0, int careerKeyPasses = 0, int careerTackles = 0,
            decimal careerAverageRating = 0m, decimal recentFormRating = 0m,
            int recentFormMatchCount = 0)
        {
            if (careerAppearances < 0 || careerGoals < 0 || careerAssists < 0 ||
                careerShots < 0 || careerKeyPasses < 0 || careerTackles < 0 ||
                careerAverageRating < 0m || careerAverageRating > 10m ||
                recentFormRating < 0m || recentFormRating > 10m ||
                recentFormMatchCount < 0 || recentFormMatchCount > 5 ||
                recentFormMatchCount > careerAppearances ||
                (careerAppearances == 0 && careerAverageRating != 0m) ||
                (recentFormMatchCount == 0 && recentFormRating != 0m))
                throw new ArgumentOutOfRangeException(nameof(careerAppearances));
            PlayerId = playerId;
            PlayerName = playerName;
            Position = position;
            ReportDate = date.Date;
            EstimatedAbilityMin = abilityMin;
            EstimatedAbilityMax = abilityMax;
            EstimatedDevelopmentMin = developmentMin;
            EstimatedDevelopmentMax = developmentMax;
            ScoutId = scoutId;
            ScoutQuality = quality;
            AnalystQuality = analystQuality;
            CareerAppearances = careerAppearances;
            CareerGoals = careerGoals;
            CareerAssists = careerAssists;
            CareerShots = careerShots;
            CareerKeyPasses = careerKeyPasses;
            CareerTackles = careerTackles;
            CareerAverageRating = decimal.Round(careerAverageRating, 2, MidpointRounding.AwayFromZero);
            RecentFormRating = decimal.Round(recentFormRating, 2, MidpointRounding.AwayFromZero);
            RecentFormMatchCount = recentFormMatchCount;
            ScoutObservedAbility = observedAbility;
            ScoutObservedPotential = observedPotential;
        }
    }
}