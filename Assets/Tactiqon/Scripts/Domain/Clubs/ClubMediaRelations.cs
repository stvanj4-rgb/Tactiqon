using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Clubs
{
    public enum PressConferenceApproach
    {
        BackTheSquad = 0,
        DemandReaction = 1,
        PraiseSupporters = 2,
        ReducePressure = 3
    }

    /// <summary>A dated record of a manager's public message and its immediate club effects.</summary>
    public sealed class PressConferenceRecord
    {
        public DateTime Date { get; }
        public PressConferenceApproach Approach { get; }
        public int ReputationBefore { get; }
        public int ReputationAfter { get; }
        public int TeamMoraleBefore { get; }
        public int TeamMoraleAfter { get; }
        public int ManagementTrustBefore { get; }
        public int ManagementTrustAfter { get; }
        public int SupporterMoodBefore { get; }
        public int SupporterMoodAfter { get; }

        public PressConferenceRecord(DateTime date, PressConferenceApproach approach,
            int reputationBefore, int reputationAfter, int teamMoraleBefore, int teamMoraleAfter,
            int managementTrustBefore, int managementTrustAfter,
            int supporterMoodBefore, int supporterMoodAfter)
        {
            if (!Enum.IsDefined(typeof(PressConferenceApproach), approach))
                throw new ArgumentOutOfRangeException(nameof(approach));
            if (reputationBefore < 0 || reputationBefore > 100 || reputationAfter < 0 || reputationAfter > 100 ||
                teamMoraleBefore < 0 || teamMoraleBefore > 100 || teamMoraleAfter < 0 || teamMoraleAfter > 100 ||
                managementTrustBefore < 0 || managementTrustBefore > 100 ||
                managementTrustAfter < 0 || managementTrustAfter > 100 ||
                supporterMoodBefore < 1 || supporterMoodBefore > 100 ||
                supporterMoodAfter < 1 || supporterMoodAfter > 100)
                throw new ArgumentOutOfRangeException(nameof(reputationBefore));
            Date = date.Date;
            Approach = approach;
            ReputationBefore = reputationBefore;
            ReputationAfter = reputationAfter;
            TeamMoraleBefore = teamMoraleBefore;
            TeamMoraleAfter = teamMoraleAfter;
            ManagementTrustBefore = managementTrustBefore;
            ManagementTrustAfter = managementTrustAfter;
            SupporterMoodBefore = supporterMoodBefore;
            SupporterMoodAfter = supporterMoodAfter;
        }
    }

    /// <summary>
    /// Persistent media standing and press-conference history for one club.
    /// Conferences are deliberately rate-limited to one per seven career days.
    /// </summary>
    public sealed class ClubMediaRelations
    {
        private readonly List<PressConferenceRecord> _history = new List<PressConferenceRecord>();
        public int Reputation { get; private set; } = 50;
        public IReadOnlyList<PressConferenceRecord> History => _history.AsReadOnly();
        public DateTime? LastConferenceDate => _history.Count == 0 ? (DateTime?)null : _history[_history.Count - 1].Date;

        public bool CanHoldConference(DateTime careerDate)
        {
            DateTime? last = LastConferenceDate;
            return !last.HasValue || careerDate.Date >= last.Value.AddDays(7).Date;
        }

        public PressConferenceRecord HoldConference(DateTime careerDate,
            PressConferenceApproach approach, ClubDynamics dynamics, ClubSupporters supporters)
        {
            if (dynamics == null) throw new ArgumentNullException(nameof(dynamics));
            if (supporters == null) throw new ArgumentNullException(nameof(supporters));
            if (!Enum.IsDefined(typeof(PressConferenceApproach), approach))
                throw new ArgumentOutOfRangeException(nameof(approach));
            if (!CanHoldConference(careerDate))
                throw new InvalidOperationException("A press conference can be held only once every seven career days.");
            if (LastConferenceDate.HasValue && careerDate.Date < LastConferenceDate.Value.Date)
                throw new ArgumentOutOfRangeException(nameof(careerDate));

            int reputationBefore = Reputation;
            int moraleBefore = dynamics.TeamMorale;
            int trustBefore = dynamics.ManagementTrust;
            int supporterMoodBefore = supporters.Mood;
            int supporterMoodChange;
            int reputationChange;
            int moraleChange;
            int trustChange;
            switch (approach)
            {
                case PressConferenceApproach.BackTheSquad:
                    reputationChange = 2; moraleChange = 3; trustChange = 2; supporterMoodChange = 1; break;
                case PressConferenceApproach.DemandReaction:
                    reputationChange = -1; moraleChange = -2; trustChange = 1; supporterMoodChange = -1; break;
                case PressConferenceApproach.PraiseSupporters:
                    reputationChange = 2; moraleChange = 1; trustChange = 1; supporterMoodChange = 4; break;
                case PressConferenceApproach.ReducePressure:
                    reputationChange = 1; moraleChange = 2; trustChange = 2; supporterMoodChange = 1; break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(approach));
            }

            dynamics.AdjustTeamMorale(moraleChange);
            dynamics.AdjustManagementTrust(trustChange);
            supporters.AdjustMood(supporterMoodChange);
            Reputation = Clamp(Reputation + reputationChange, 0, 100);
            var record = new PressConferenceRecord(careerDate, approach,
                reputationBefore, Reputation, moraleBefore, dynamics.TeamMorale,
                trustBefore, dynamics.ManagementTrust, supporterMoodBefore, supporters.Mood);
            _history.Add(record);
            if (_history.Count > 20) _history.RemoveAt(0);
            return record;
        }

        internal void RestoreState(int reputation, IEnumerable<PressConferenceRecord> history)
        {
            if (reputation < 0 || reputation > 100)
                throw new ArgumentOutOfRangeException(nameof(reputation));
            _history.Clear();
            if (history != null)
            {
                DateTime previous = DateTime.MinValue;
                foreach (PressConferenceRecord record in history)
                {
                    if (record == null || record.Date < previous)
                        throw new FormatException("Saved press-conference history is invalid or out of order.");
                    _history.Add(record);
                    previous = record.Date;
                }
            }
            if (_history.Count > 20 || (_history.Count > 0 &&
                _history[_history.Count - 1].ReputationAfter != reputation))
                throw new FormatException("Saved media reputation does not match its press history.");
            Reputation = reputation;
        }

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;
    }
}