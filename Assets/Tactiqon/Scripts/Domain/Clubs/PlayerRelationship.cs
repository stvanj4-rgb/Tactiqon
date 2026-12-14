using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>A persistent, gradually developing bond between two teammates.</summary>
    public sealed class PlayerRelationship
    {
        public string FirstPlayerId { get; }
        public string SecondPlayerId { get; }
        public int Affinity { get; private set; }
        public int SharedAppearances { get; private set; }

        public PlayerRelationship(string firstPlayerId, string secondPlayerId,
            int affinity, int sharedAppearances)
        {
            if (string.IsNullOrWhiteSpace(firstPlayerId) || string.IsNullOrWhiteSpace(secondPlayerId) ||
                string.Equals(firstPlayerId, secondPlayerId, StringComparison.Ordinal))
                throw new ArgumentException("A relationship requires two different player IDs.");
            if (affinity < -100 || affinity > 100) throw new ArgumentOutOfRangeException(nameof(affinity));
            if (sharedAppearances < 0) throw new ArgumentOutOfRangeException(nameof(sharedAppearances));
            if (string.CompareOrdinal(firstPlayerId, secondPlayerId) > 0)
            {
                FirstPlayerId = secondPlayerId;
                SecondPlayerId = firstPlayerId;
            }
            else
            {
                FirstPlayerId = firstPlayerId;
                SecondPlayerId = secondPlayerId;
            }
            Affinity = affinity;
            SharedAppearances = sharedAppearances;
        }

        internal void RecordAppearance(int change)
        {
            Affinity = Math.Max(-100, Math.Min(100, Affinity + change));
            SharedAppearances = checked(SharedAppearances + 1);
        }
    }
}