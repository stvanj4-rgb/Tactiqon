using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;

namespace Tactiqon.Application.Transfers
{
    public sealed partial class TransferMarket
    {
        private readonly Dictionary<string, LoanAgreement> _loans =
            new Dictionary<string, LoanAgreement>(StringComparer.Ordinal);

        private LoanAgreement GetActiveLoan(string playerId) =>
            _loans.Values.FirstOrDefault(item => item.PlayerId == playerId && item.Status == LoanAgreementStatus.Active);

        private bool IsPlayerOnActiveLoan(string playerId) => GetActiveLoan(playerId) != null;

        public IReadOnlyCollection<LoanAgreement> Loans =>
            _loans.Values.OrderBy(item => item.StartDate).ThenBy(item => item.Id, StringComparer.Ordinal).ToList().AsReadOnly();

        /// <summary>Temporarily registers a player with another club. The parent contract and permanent transfer history remain untouched; the borrowing club assumes the full weekly wage.</summary>
        public LoanAgreement ArrangeLoan(string loanId, string playerId, string borrowingClubId,
            DateTime startDate, DateTime endDate, long loanFee, ClubTeamType borrowingTeam)
        {
            if (loanFee < 0) throw new ArgumentOutOfRangeException(nameof(loanFee));
            EnsureWindow(startDate);
            if (string.IsNullOrWhiteSpace(loanId)) throw new ArgumentException("Loan id is required.", nameof(loanId));
            if (_loans.ContainsKey(loanId)) throw new InvalidOperationException("Loan id already exists.");
            if (IsPlayerOnActiveLoan(playerId))
                throw new InvalidOperationException("Player is already out on loan.");
            if (_offers.Values.Any(item => item.PlayerId == playerId &&
                (item.Status == TransferOfferStatus.Pending || item.Status == TransferOfferStatus.Accepted)))
                throw new InvalidOperationException("A player with an active transfer negotiation cannot be loaned.");
            Player player = GetPlayer(playerId);
            Club parent = FindOwner(playerId);
            Club borrower = GetClub(borrowingClubId);
            if (parent == null) throw new InvalidOperationException("Only a player registered to a club can be loaned.");
            if (parent.Id == borrower.Id) throw new InvalidOperationException("A club cannot loan a player to itself.");
            if (!player.IsActive || player.Contract.IsExpired(startDate))
                throw new InvalidOperationException("Player must have an active, unexpired contract.");
            if (endDate.Date <= startDate.Date || endDate.Date > startDate.Date.AddDays(365))
                throw new ArgumentException("A loan must last between 1 and 365 days.", nameof(endDate));
            if (player.Contract.EndDate.Date < endDate.Date)
                throw new InvalidOperationException("The loan cannot outlast the player's parent-club contract.");
            if (!borrower.Finances.CanAffordTransfer(loanFee))
                throw new InvalidOperationException("Borrowing club cannot afford the loan fee.");
            if (!borrower.Finances.CanAffordWeeklyWage(player.Contract.WeeklyWage))
                throw new InvalidOperationException("Borrowing club cannot afford the player's weekly wage.");
            if (parent.Squads.GetAllPlayers().Count <= 1)
                throw new InvalidOperationException("The parent club must retain at least one registered player.");
            if (parent.Squads.GetPlayers(ClubTeamType.FirstTeam).Any(item => item.Id == playerId) &&
                parent.Squads.GetPlayers(ClubTeamType.FirstTeam).Count <= 11)
                throw new InvalidOperationException("The parent club cannot loan away a player when it would leave fewer than eleven first-team players.");
            ValidateDestinationSquad(borrower, borrowingTeam, player);

            ClubTeamType parentTeam;
            if (!parent.Squads.TryGetTeam(playerId, out parentTeam))
                throw new InvalidOperationException("Player is no longer registered with the parent club.");

            string transactionId = "loan_" + loanId;
            string outgoingTransactionId = transactionId + "_out";
            string incomingTransactionId = transactionId + "_in";
            if (borrower.Finances.Transactions.Any(item => item.Id == outgoingTransactionId) ||
                parent.Finances.Transactions.Any(item => item.Id == incomingTransactionId))
                throw new InvalidOperationException("A loan financial transaction with this ID already exists.");
            if (loanFee > long.MaxValue - parent.Finances.Balance ||
                loanFee > long.MaxValue - parent.Finances.TransferBudget)
                throw new InvalidOperationException("The parent club cannot safely record the loan income.");

            var agreement = new LoanAgreement(loanId, playerId, parent.Id, borrower.Id,
                (int)parentTeam, startDate, endDate, loanFee);
            parent.Squads.RemovePlayer(playerId);
            bool registeredWithBorrower = false;
            try
            {
                borrower.Squads.AddPlayer(borrowingTeam, player);
                registeredWithBorrower = true;
                _loans.Add(loanId, agreement);

                // All failure-prone financial conditions and transaction IDs were checked
                // before changing either club. The records now commit as one validated deal.
                borrower.Finances.Record(new FinancialTransaction(outgoingTransactionId, startDate,
                    FinancialTransactionType.TransferExpense, loanFee, "Loan fee: " + player.FullName));
                parent.Finances.Record(new FinancialTransaction(incomingTransactionId, startDate,
                    FinancialTransactionType.TransferIncome, loanFee, "Loan fee: " + player.FullName));
                RecalculateWages(parent);
                RecalculateWages(borrower);
            }
            catch
            {
                _loans.Remove(loanId);
                if (registeredWithBorrower)
                    borrower.Squads.RemovePlayer(playerId);
                parent.Squads.AddPlayer(parentTeam, player);
                throw;
            }
            return agreement;
        }

        /// <summary>Extends an active loan by mutual agreement, without changing permanent ownership or wages.</summary>
        public void ExtendLoan(string loanId, DateTime agreementDate, DateTime newEndDate)
        {
            if (!_loans.TryGetValue(loanId, out LoanAgreement loan))
                throw new KeyNotFoundException("Loan agreement not found.");
            if (loan.Status != LoanAgreementStatus.Active)
                throw new InvalidOperationException("Only an active loan can be extended.");
            if (agreementDate.Date >= loan.EndDate.Date)
                throw new InvalidOperationException("A loan extension must be agreed before the current end date.");
            Player player = GetPlayer(loan.PlayerId);
            loan.ExtendEndDate(newEndDate, player.Contract.EndDate);
        }

        /// <summary>Returns a loanee before the agreed date when the parent club needs the player back.</summary>
        public void RecallLoan(string loanId, DateTime recallDate)
        {
            if (!_loans.TryGetValue(loanId, out LoanAgreement loan))
                throw new KeyNotFoundException("Loan agreement not found.");
            if (loan.Status != LoanAgreementStatus.Active)
                throw new InvalidOperationException("Only an active loan can be recalled.");
            if (recallDate.Date <= loan.StartDate.Date || recallDate.Date >= loan.EndDate.Date)
                throw new InvalidOperationException("A recall must happen after the loan starts and before its agreed end date.");
            Club parent = GetClub(loan.ParentClubId);
            Player player = GetPlayer(loan.PlayerId);
            ClubTeamType returnTeam = ResolveReturnTeam(parent, (ClubTeamType)loan.ParentSquadType, player);
            ValidateDestinationSquad(parent, returnTeam, player);
            loan.BringForwardEndDate(recallDate);
            ReturnLoan(loanId, recallDate);
        }

        public void ReturnLoan(string loanId, DateTime returnDate)
        {
            if (!_loans.TryGetValue(loanId, out LoanAgreement loan))
                throw new KeyNotFoundException("Loan agreement not found.");
            if (loan.Status != LoanAgreementStatus.Active)
                throw new InvalidOperationException("Loan has already been returned.");
            if (returnDate.Date < loan.EndDate.Date)
                throw new InvalidOperationException("A loan cannot be returned before its agreed end date.");
            Club borrower = GetClub(loan.BorrowingClubId);
            Club parent = GetClub(loan.ParentClubId);
            Player player = GetPlayer(loan.PlayerId);
            if (FindOwner(player.Id)?.Id != borrower.Id)
                throw new InvalidOperationException("The loaned player is no longer registered with the borrowing club.");
            ClubTeamType parentTeam = ResolveReturnTeam(parent, (ClubTeamType)loan.ParentSquadType, player);
            ValidateDestinationSquad(parent, parentTeam, player);
            borrower.Squads.RemovePlayer(player.Id);
            parent.Squads.AddPlayer(parentTeam, player);
            loan.MarkReturned();
            RecalculateWages(borrower);
            RecalculateWages(parent);
        }

        private static ClubTeamType ResolveReturnTeam(Club parent, ClubTeamType originalTeam, Player player)
        {
            var candidates = new List<ClubTeamType> { originalTeam };
            if (player.Age >= 20)
            {
                candidates.Add(ClubTeamType.FirstTeam);
                candidates.Add(ClubTeamType.BTeam);
            }
            else if (player.Age >= 16)
            {
                candidates.Add(ClubTeamType.U19);
                candidates.Add(ClubTeamType.FirstTeam);
                candidates.Add(ClubTeamType.BTeam);
            }
            else
            {
                candidates.Add(ClubTeamType.U15);
                candidates.Add(ClubTeamType.U19);
            }

            foreach (ClubTeamType candidate in candidates.Distinct())
            {
                try
                {
                    ValidateDestinationSquad(parent, candidate, player);
                    return candidate;
                }
                catch (InvalidOperationException)
                {
                    // A full or age-ineligible squad is skipped; another eligible team may have room.
                }
            }
            throw new InvalidOperationException("The parent club has no eligible squad space for the returning loanee.");
        }

        public int ProcessDueLoanReturns(DateTime date)
        {
            int returned = 0;
            foreach (LoanAgreement loan in _loans.Values
                .Where(item => item.Status == LoanAgreementStatus.Active && date.Date >= item.EndDate.Date)
                .OrderBy(item => item.EndDate).ThenBy(item => item.Id, StringComparer.Ordinal).ToList())
            {
                try
                {
                    ReturnLoan(loan.Id, date);
                    returned++;
                }
                catch (InvalidOperationException)
                {
                    // Keep the agreement active until the parent club has an eligible squad place.
                }
            }
            return returned;
        }

        public void RestoreLoans(IEnumerable<LoanAgreement> loans)
        {
            if (loans == null) throw new ArgumentNullException(nameof(loans));
            List<LoanAgreement> restored = loans.ToList();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var activePlayers = new HashSet<string>(StringComparer.Ordinal);
            foreach (LoanAgreement loan in restored)
            {
                if (loan == null || string.IsNullOrWhiteSpace(loan.Id) ||
                    !_world.Players.ContainsKey(loan.PlayerId) ||
                    !_world.Clubs.ContainsKey(loan.ParentClubId) ||
                    !_world.Clubs.ContainsKey(loan.BorrowingClubId) ||
                    loan.ParentClubId == loan.BorrowingClubId || !ids.Add(loan.Id) ||
                    (loan.Status == LoanAgreementStatus.Active && !activePlayers.Add(loan.PlayerId)))
                    throw new FormatException("Restored loan market contains an invalid or duplicate agreement.");
                if (loan.Status == LoanAgreementStatus.Active &&
                    (FindOwner(loan.PlayerId)?.Id != loan.BorrowingClubId ||
                     GetPlayer(loan.PlayerId).Contract.EndDate.Date < loan.EndDate.Date))
                    throw new FormatException("An active saved loan must match the player's current club registration and contract term.");
            }
            _loans.Clear();
            foreach (LoanAgreement loan in restored) _loans.Add(loan.Id, loan);
        }
    }
}