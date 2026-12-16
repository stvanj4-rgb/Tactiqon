using System;

namespace Tactiqon.Domain.Transfers
{
    public enum ContingentTransferPaymentStatus { Pending, Paid }

    /// <summary>A transfer add-on paid when the player reaches a post-transfer appearance milestone.</summary>
    public sealed class ContingentTransferPayment
    {
        public string Id { get; }
        public string PlayerId { get; }
        public string BuyingClubId { get; }
        public string SellingClubId { get; }
        public DateTime TransferDate { get; }
        public long Amount { get; }
        public int BaselineAppearances { get; }
        public int RequiredAdditionalAppearances { get; }
        public ContingentTransferPaymentStatus Status { get; private set; }

        public ContingentTransferPayment(string id, string playerId, string buyingClubId,
            string sellingClubId, DateTime transferDate, long amount, int baselineAppearances,
            int requiredAdditionalAppearances = 20)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(playerId) ||
                string.IsNullOrWhiteSpace(buyingClubId) || string.IsNullOrWhiteSpace(sellingClubId) ||
                buyingClubId == sellingClubId)
                throw new ArgumentException("A contingent payment requires a valid transfer and two clubs.");
            if (amount <= 0 || baselineAppearances < 0 ||
                requiredAdditionalAppearances < 1 || requiredAdditionalAppearances > 100)
                throw new ArgumentOutOfRangeException(nameof(amount));
            Id = id; PlayerId = playerId; BuyingClubId = buyingClubId;
            SellingClubId = sellingClubId; TransferDate = transferDate.Date;
            Amount = amount; BaselineAppearances = baselineAppearances;
            RequiredAdditionalAppearances = requiredAdditionalAppearances;
            Status = ContingentTransferPaymentStatus.Pending;
        }

        public bool IsDue(int currentCareerAppearances) =>
            Status == ContingentTransferPaymentStatus.Pending &&
            currentCareerAppearances >= BaselineAppearances + RequiredAdditionalAppearances;

        public void MarkPaid()
        {
            if (Status != ContingentTransferPaymentStatus.Pending)
                throw new InvalidOperationException("Contingent payment is no longer pending.");
            Status = ContingentTransferPaymentStatus.Paid;
        }

        public void RestoreStatus(ContingentTransferPaymentStatus status)
        {
            if (!Enum.IsDefined(typeof(ContingentTransferPaymentStatus), status))
                throw new ArgumentOutOfRangeException(nameof(status));
            Status = status;
        }
    }
}
