using System;

namespace Tactiqon.Domain.Transfers
{
    public enum LoanAgreementStatus { Active, Returned }

    /// <summary>Records a temporary registration at a borrowing club without changing the player's permanent contract or transfer history.</summary>
    public sealed class LoanAgreement
    {
        public string Id { get; }
        public string PlayerId { get; }
        public string ParentClubId { get; }
        public string BorrowingClubId { get; }
        public int ParentSquadType { get; }
        public DateTime StartDate { get; }
        public DateTime EndDate { get; private set; }
        public long LoanFee { get; }
        public LoanAgreementStatus Status { get; private set; }

        public LoanAgreement(string id, string playerId, string parentClubId, string borrowingClubId,
            int parentSquadType, DateTime startDate, DateTime endDate, long loanFee)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(playerId) ||
                string.IsNullOrWhiteSpace(parentClubId) || string.IsNullOrWhiteSpace(borrowingClubId) ||
                parentClubId == borrowingClubId)
                throw new ArgumentException("Loan identity and distinct clubs are required.");
            if (!Enum.IsDefined(typeof(Tactiqon.Domain.Clubs.ClubTeamType), parentSquadType))
                throw new ArgumentOutOfRangeException(nameof(parentSquadType));
            if (endDate.Date <= startDate.Date || endDate.Date > startDate.Date.AddDays(365))
                throw new ArgumentException("A loan must last between 1 and 365 days.");
            if (loanFee < 0) throw new ArgumentOutOfRangeException(nameof(loanFee));
            Id = id; PlayerId = playerId; ParentClubId = parentClubId; BorrowingClubId = borrowingClubId;
            ParentSquadType = parentSquadType; StartDate = startDate.Date; EndDate = endDate.Date;
            LoanFee = loanFee; Status = LoanAgreementStatus.Active;
        }

        internal void ExtendEndDate(DateTime newEndDate, DateTime contractEndDate)
        {
            if (newEndDate.Date <= EndDate.Date)
                throw new ArgumentException("An extension must move the loan end date later.", nameof(newEndDate));
            if (newEndDate.Date > StartDate.Date.AddDays(365) || newEndDate.Date > contractEndDate.Date)
                throw new ArgumentException("The extended loan cannot exceed 365 days or the parent contract.", nameof(newEndDate));
            EndDate = newEndDate.Date;
        }

        internal void BringForwardEndDate(DateTime returnDate)
        {
            if (returnDate.Date <= StartDate.Date || returnDate.Date >= EndDate.Date)
                throw new ArgumentException("An early return date must fall inside the active loan period.", nameof(returnDate));
            EndDate = returnDate.Date;
        }

        internal void RestoreStatus(LoanAgreementStatus status)
        {
            if (!Enum.IsDefined(typeof(LoanAgreementStatus), status))
                throw new ArgumentOutOfRangeException(nameof(status));
            Status = status;
        }

        internal void MarkReturned()
        {
            if (Status != LoanAgreementStatus.Active)
                throw new InvalidOperationException("Only an active loan can be returned.");
            Status = LoanAgreementStatus.Returned;
        }
    }
}