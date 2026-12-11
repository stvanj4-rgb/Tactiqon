using System;

namespace Tactiqon.Application.Career
{
    /// <summary>Minimal persistent career state. Save serialization will be added separately.</summary>
    public sealed class CareerState
    {
        public string CareerId { get; }
        public string ActiveClubId { get; private set; }
        public int SeasonNumber { get; private set; }
        public DateTime CurrentDate { get; private set; }

        public CareerState(string careerId, string activeClubId, DateTime startDate)
        {
            if (string.IsNullOrWhiteSpace(careerId)) throw new ArgumentException("Career id is required.", nameof(careerId));
            if (string.IsNullOrWhiteSpace(activeClubId)) throw new ArgumentException("Active club id is required.", nameof(activeClubId));
            CareerId = careerId;
            ActiveClubId = activeClubId;
            SeasonNumber = 1;
            CurrentDate = startDate.Date;
        }

        public void AdvanceDay()
        {
            CurrentDate = CurrentDate.AddDays(1);
        }

        public void BeginNextSeason()
        {
            SeasonNumber++;
        }

        public void SetActiveClub(string clubId)
        {
            if (string.IsNullOrWhiteSpace(clubId)) throw new ArgumentException("Active club id is required.", nameof(clubId));
            ActiveClubId = clubId;
        }
    }
}
