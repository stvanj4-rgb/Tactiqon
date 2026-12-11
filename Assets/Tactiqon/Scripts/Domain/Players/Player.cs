using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Players
{
    /// <summary>Persistent identity and football profile for one player.</summary>
    public sealed class Player
    {
        public string Id { get; }
        public string FullName { get; }
        public int Age { get; private set; }
        public string PrimaryPosition { get; }
        public PlayerAttributes Attributes { get; private set; }
        public PlayerCareerHistory CareerHistory { get; }
        public PlayerDevelopmentProfile DevelopmentProfile { get; }
        public PlayerCondition Condition { get; }
        public PlayerContract Contract { get; private set; }
        private readonly List<PlayerTransferRecord> _transferHistory = new List<PlayerTransferRecord>();
        public IReadOnlyList<PlayerTransferRecord> TransferHistory => _transferHistory.AsReadOnly();
        public int TransferCount => _transferHistory.Count;
        public long TotalTransferFees => _transferHistory.Sum(item => item.Fee);
        public PlayerCareerStatus CareerStatus { get; private set; }
        public bool IsActive => CareerStatus == PlayerCareerStatus.Active;

        public Player(string id, string fullName, int age, string primaryPosition, PlayerAttributes attributes)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Player id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Player name is required.", nameof(fullName));
            if (age < 12 || age > 45) throw new ArgumentOutOfRangeException(nameof(age));
            if (string.IsNullOrWhiteSpace(primaryPosition)) throw new ArgumentException("Position is required.", nameof(primaryPosition));
            Id = id;
            FullName = fullName;
            Age = age;
            PrimaryPosition = primaryPosition;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            CareerHistory = new PlayerCareerHistory();
            DevelopmentProfile = PlayerDevelopmentProfile.CreateFor(id, attributes);
            Condition = new PlayerCondition();
            CareerStatus = PlayerCareerStatus.Active;
            int overall = (attributes.Pace + attributes.Shooting + attributes.Passing + attributes.Technique +
                attributes.Defending + attributes.Physical + attributes.Stamina) / 7;
            Contract = new PlayerContract(new DateTime(2026, 7, 1), new DateTime(2029, 6, 30),
                200 + overall * 30L);
        }

        public void TransferContract(DateTime date, DateTime endDate, long weeklyWage)
        {
            Contract.Transfer(date, endDate, weeklyWage);
        }

        public void RecordTransfer(PlayerTransferRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (_transferHistory.Any(item => item.Date == record.Date && item.FromClubId == record.FromClubId &&
                item.ToClubId == record.ToClubId && item.Fee == record.Fee))
                throw new InvalidOperationException("Duplicate player transfer history entry.");
            _transferHistory.Add(record);
        }

        internal void ApplySeasonDevelopment(PlayerAttributes attributes)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            if (!IsActive) throw new InvalidOperationException("A retired player cannot develop further.");
            if (Age >= 45) throw new InvalidOperationException("A player cannot age beyond 45.");
            Age++;
            Attributes = attributes;
        }

        public void Retire()
        {
            if (!IsActive) return;
            CareerStatus = PlayerCareerStatus.Retired;
        }
    }
}