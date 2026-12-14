using System;

namespace Tactiqon.Domain.Transfers
{
    /// <summary>Persistent sporting and negotiating relationship between two clubs.</summary>
    public sealed class ClubTransferRelationship
    {
        public string FirstClubId { get; }
        public string SecondClubId { get; }
        public int Trust { get; private set; }
        public int Rivalry { get; private set; }
        public int CompletedTransfers { get; private set; }
        public int AcceptedOffers { get; private set; }
        public int RejectedOffers { get; private set; }
        public int NegotiationScore => Trust - Rivalry / 2;

        public ClubTransferRelationship(string firstClubId, string secondClubId,
            int trust = 50, int rivalry = 0, int completedTransfers = 0,
            int acceptedOffers = 0, int rejectedOffers = 0)
        {
            if (string.IsNullOrWhiteSpace(firstClubId) ||
                string.IsNullOrWhiteSpace(secondClubId) || firstClubId == secondClubId)
                throw new ArgumentException("Two distinct club IDs are required.");
            if (trust < 0 || trust > 100 || rivalry < 0 || rivalry > 100 ||
                completedTransfers < 0 || acceptedOffers < 0 || rejectedOffers < 0 ||
                completedTransfers > acceptedOffers)
                throw new ArgumentOutOfRangeException(nameof(trust));
            if (string.CompareOrdinal(firstClubId, secondClubId) <= 0)
            {
                FirstClubId = firstClubId;
                SecondClubId = secondClubId;
            }
            else
            {
                FirstClubId = secondClubId;
                SecondClubId = firstClubId;
            }
            Trust = trust;
            Rivalry = rivalry;
            CompletedTransfers = completedTransfers;
            AcceptedOffers = acceptedOffers;
            RejectedOffers = rejectedOffers;
        }

        public bool Involves(string firstClubId, string secondClubId) =>
            (FirstClubId == firstClubId && SecondClubId == secondClubId) ||
            (FirstClubId == secondClubId && SecondClubId == firstClubId);

        public void SetRivalry(int value)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(nameof(value));
            Rivalry = value;
        }

        public void RecordOfferAccepted()
        {
            AcceptedOffers++;
            Trust = Clamp(Trust + 2, 0, 100);
        }

        public void RecordOfferRejected()
        {
            RejectedOffers++;
            Trust = Clamp(Trust - 1, 0, 100);
        }

        public void RecordTransferCompleted()
        {
            CompletedTransfers++;
            Trust = Clamp(Trust + 3, 0, 100);
        }

        private static int Clamp(int value, int minimum, int maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));
    }
}
