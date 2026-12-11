using System;

namespace Tactiqon.Domain.Players
{
    /// <summary>Persistent identity and football profile for one player.</summary>
    public sealed class Player
    {
        public string Id { get; }
        public string FullName { get; }
        public int Age { get; }
        public string PrimaryPosition { get; }
        public PlayerAttributes Attributes { get; }
        public PlayerCareerHistory CareerHistory { get; }

        public Player(string id, string fullName, int age, string primaryPosition, PlayerAttributes attributes)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Player id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Player name is required.", nameof(fullName));
            if (age < 12 || age > 60) throw new ArgumentOutOfRangeException(nameof(age));
            if (string.IsNullOrWhiteSpace(primaryPosition)) throw new ArgumentException("Position is required.", nameof(primaryPosition));
            Id = id;
            FullName = fullName;
            Age = age;
            PrimaryPosition = primaryPosition;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            CareerHistory = new PlayerCareerHistory();
        }
    }
}
