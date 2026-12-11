using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Players;
namespace Tactiqon.Domain.Clubs
{
    public sealed class ClubScoutingDepartment
    {
        private readonly Dictionary<string, ScoutingReport> _reports = new Dictionary<string, ScoutingReport>(StringComparer.Ordinal);
        private readonly ClubStaffDepartment _staff;
        public ClubScoutingDepartment(ClubStaffDepartment staff) { _staff = staff ?? throw new ArgumentNullException(nameof(staff)); }
        public IReadOnlyCollection<ScoutingReport> Reports => _reports.Values.ToList().AsReadOnly();
        public ScoutingReport Scout(Player player, ClubStaffMember scout, DateTime date)
        {
            if (player == null || scout == null) throw new ArgumentNullException(player == null ? nameof(player) : nameof(scout));
            if (scout.Role != StaffRole.Scout || !_staff.Members.Any(member => member.Id == scout.Id))
                throw new InvalidOperationException("Only a scout employed by this club can create scouting reports.");
            int overall = (player.Attributes.Pace + player.Attributes.Shooting + player.Attributes.Passing +
                player.Attributes.Technique + player.Attributes.Defending + player.Attributes.Physical + player.Attributes.Stamina) / 7;
            int uncertainty = Math.Max(2, 22 - scout.Quality / 5);
            var report = new ScoutingReport(player.Id, player.FullName, player.PrimaryPosition, date,
                Math.Max(1, overall - uncertainty), Math.Min(100, overall + uncertainty),
                Math.Max(1, player.DevelopmentProfile.DevelopmentRate - uncertainty),
                Math.Min(100, player.DevelopmentProfile.DevelopmentRate + uncertainty), scout.Id, scout.Quality);
            _reports[player.Id] = report;
            return report;
        }
        public bool TryGetReport(string playerId, out ScoutingReport report) => _reports.TryGetValue(playerId, out report);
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
        internal ScoutingReport(string playerId, string playerName, string position, DateTime date,
            int abilityMin, int abilityMax, int developmentMin, int developmentMax, string scoutId, int quality)
        {
            PlayerId = playerId; PlayerName = playerName; Position = position; ReportDate = date.Date;
            EstimatedAbilityMin = abilityMin; EstimatedAbilityMax = abilityMax;
            EstimatedDevelopmentMin = developmentMin; EstimatedDevelopmentMax = developmentMax;
            ScoutId = scoutId; ScoutQuality = quality;
        }
    }
}