using System;
namespace Tactiqon.Domain.Transfers
{
    public enum TransferOfferStatus { Pending, Accepted, Rejected, Completed, Cancelled }
    public sealed class TransferOffer
    {
        public string Id { get; }
        public string PlayerId { get; }
        public string SellingClubId { get; }
        public string BuyingClubId { get; }
        public long Fee { get; }
        public DateTime OfferDate { get; }
        public TransferOfferStatus Status { get; private set; }
        public TransferOffer(string id, string playerId, string sellingClubId, string buyingClubId, long fee, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(playerId) ||
                string.IsNullOrWhiteSpace(sellingClubId) || string.IsNullOrWhiteSpace(buyingClubId))
                throw new ArgumentException("Offer identity and clubs are required.");
            if (sellingClubId == buyingClubId || fee < 0) throw new ArgumentOutOfRangeException(nameof(fee));
            Id = id; PlayerId = playerId; SellingClubId = sellingClubId; BuyingClubId = buyingClubId;
            Fee = fee; OfferDate = date.Date; Status = TransferOfferStatus.Pending;
        }
        public void Accept() { EnsurePending(); Status = TransferOfferStatus.Accepted; }
        public void Reject() { EnsurePending(); Status = TransferOfferStatus.Rejected; }
        public void Complete() { if (Status != TransferOfferStatus.Accepted) throw new InvalidOperationException("Only accepted offers can complete."); Status = TransferOfferStatus.Completed; }
        private void EnsurePending() { if (Status != TransferOfferStatus.Pending) throw new InvalidOperationException("Offer is no longer pending."); }
    }
}