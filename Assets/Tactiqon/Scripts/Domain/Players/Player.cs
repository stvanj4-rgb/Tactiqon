using System;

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