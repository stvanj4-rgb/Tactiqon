using System;

namespace Tactiqon.Application.Career
{
    /// <summary>Minimal persistent career state. Full world snapshots are handled by the save layer.</summary>
    public sealed class CareerState
    {
        public string CareerId { get; }
        public string ActiveClubId { get; private set; }
        public int SeasonNumber { get; private set; }
        public DateTime CurrentDate { get; private set; }

        public CareerState(string careerId, string activeClubId, DateTime startDate)
            : this(careerId, activeClubId, 1, startDate)
        {
        }

        public CareerState(string careerId, string activeClubId, int seasonNumber, DateTime currentDate)
        {
            if (string.IsNullOrWhiteSpace(careerId)) throw new ArgumentException("Career id is required.", nameof(careerId));
            if (string.IsNullOrWhiteSpace(activeClubId)) throw new ArgumentException("Active club id is required.", nameof(activeClubId));
            if (seasonNumber < 1) throw new ArgumentOutOfRangeException(nameof(seasonNumber));
            CareerId = careerId;
            ActiveClubId = activeClubId;
            SeasonNumber = seasonNumber;
            CurrentDate = currentDate.Date;
        }

        public void AdvanceDay()
        {
            CurrentDate = CurrentDate.AddDays(1);
        }

        public void BeginNextSeason()
        {
            BeginNextSeason(CurrentDate);
        }

        public void BeginNextSeason(DateTime seasonStartDate)
        {
            if (seasonStartDate.Date < CurrentDate.Date)
                throw new ArgumentOutOfRangeException(nameof(seasonStartDate),
                    "A new season cannot begin before the current career date.");
            SeasonNumber++;
            CurrentDate = seasonStartDate.Date;
        }

        public void SetActiveClub(string clubId)
        {
            if (string.IsNullOrWhiteSpace(clubId)) throw new ArgumentException("Active club id is required.", nameof(clubId));
            ActiveClubId = clubId;
        }
    }
}
