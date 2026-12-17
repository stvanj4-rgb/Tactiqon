using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Unity.Scripting.LifecycleManagement;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;
using Tactiqon.Domain.Players;
using Tactiqon.Domain.Transfers;
namespace Tactiqon.Application.Transfers
{
    [AutoStaticsCleanup]
    public sealed partial class TransferMarket
    {
        private static readonly ConditionalWeakTable<GeneratedFootballWorld, TransferMarket> SharedMarkets = new ConditionalWeakTable<GeneratedFootballWorld, TransferMarket>();
        private readonly GeneratedFootballWorld _world;
        private readonly Dictionary<string, TransferOffer> _offers = new Dictionary<string, TransferOffer>(StringComparer.Ordinal);
        private readonly HashSet<string> _completedTransfers = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<ContingentTransferPayment> _contingentPayments = new List<ContingentTransferPayment>();
        public IReadOnlyList<ContingentTransferPayment> ContingentPayments => _contingentPayments.AsReadOnly();
        private readonly Dictionary<string, ClubTransferRelationship> _clubRelationships =
            new Dictionary<string, ClubTransferRelationship>(StringComparer.Ordinal);
        public IReadOnlyCollection<ClubTransferRelationship> ClubRelationships =>
            _clubRelationships.Values.OrderBy(item => item.FirstClubId, StringComparer.Ordinal)
                .ThenBy(item => item.SecondClubId, StringComparer.Ordinal).ToList().AsReadOnly();
        public IReadOnlyCollection<TransferOffer> Offers => _offers.Values.ToList().AsReadOnly();
        public IReadOnlyList<Player> FreeAgents => _world.FreeAgents.Values.OrderBy(player => player.FullName).ToList().AsReadOnly();
        public TransferMarket(GeneratedFootballWorld world) { _world = world ?? throw new ArgumentNullException(nameof(world)); }

        public static TransferMarket ForWorld(GeneratedFootballWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            return SharedMarkets.GetValue(world, key => new TransferMarket(key));
        }

        public int ProcessPendingOffers(DateTime date)
        {
            return ProcessPendingOffers(date, null);
        }

        /// <summary>
        /// Lets AI selling clubs answer matured offers while preserving the user's
        /// authority over offers received by the managed club.
        /// </summary>
        public int ProcessPendingOffers(DateTime date, string managedClubId)
        {
            int processed = 0;
            foreach (TransferOffer offer in _offers.Values
                .Where(item => item.Status == TransferOfferStatus.Pending &&
                    date.Date >= item.OfferDate.AddDays(3))
                .OrderBy(item => item.OfferDate).ThenBy(item => item.Id, StringComparer.Ordinal).ToList())
            {
                // Offers have a fixed completion period. Expire them even when the
                // managed club is the seller; otherwise they can remain pending forever.
                if (date.Date > offer.OfferDate.AddDays(7))
                {
                    offer.Reject();
                    processed++;
                    continue;
                }

                // The user still decides whether to accept or reject a valid offer
                // received by the managed club.
                if (!string.IsNullOrWhiteSpace(managedClubId) &&
                    offer.SellingClubId == managedClubId)
                    continue;

                Player player = GetPlayer(offer.PlayerId);
                Club seller = FindOwner(player.Id);
                if (seller == null || seller.Id != offer.SellingClubId || player.Contract.IsExpired(date))
                {
                    offer.Reject();
                    processed++;
                    continue;
                }

                Club buyer = GetClub(offer.BuyingClubId);
                if (!buyer.Finances.CanAffordTransfer(offer.Fee) ||
                    !buyer.Finances.CanAffordWeeklyWage(player.Contract.WeeklyWage))
                {
                    offer.Reject();
                    processed++;
                    continue;
                }

                long requiredFee = EstimateMinimumAcceptedFee(player, seller, buyer, date);
                ClubTransferRelationship relationship = GetClubRelationship(offer.SellingClubId, offer.BuyingClubId);
                double trustAdjustment = (50 - relationship.Trust) * 0.00025;
                double rivalryAdjustment = relationship.Rivalry * 0.00020;
                requiredFee = Math.Max(1000, (long)(requiredFee * (1.0 + trustAdjustment + rivalryAdjustment)));
                if (offer.Fee >= requiredFee)
                {
                    offer.Accept();
                    relationship.RecordOfferAccepted();
                }
                else
                {
                    offer.Reject();
                    relationship.RecordOfferRejected();
                }
                processed++;
            }
            return processed;
        }

        /// <summary>
        /// Completes accepted AI-to-AI transfers automatically. Any deal involving the
        /// managed club remains available for the user to complete or decline manually.
        /// </summary>
        public int CompleteAcceptedAiTransfers(DateTime date, string managedClubId)
        {
            int completed = 0;
            foreach (TransferOffer offer in _offers.Values
                .Where(item => item.Status == TransferOfferStatus.Accepted &&
                    (string.IsNullOrWhiteSpace(managedClubId) ||
                     (item.SellingClubId != managedClubId && item.BuyingClubId != managedClubId)))
                .OrderBy(item => item.OfferDate).ThenBy(item => item.Id, StringComparer.Ordinal).ToList())
            {
                Club buyer = GetClub(offer.BuyingClubId);
                if (buyer.Squads.GetPlayers(ClubTeamType.FirstTeam).Count >= 28)
                    continue;
                try
                {
                    CompleteTransfer(offer.Id, ClubTeamType.FirstTeam, date);
                    completed++;
                }
                catch (InvalidOperationException)
                {
                    // A stale offer or changed squad/budget must not stop other AI deals.
                }
            }
            return completed;
        }

        private static int GetOverall(Player player) => PlayerRatingCalculator.GetOverall(player);

        public static long EstimateMinimumAcceptedFee(Player player, Club sellingClub, Club buyingClub, DateTime date)
        {
            if (player == null || sellingClub == null || buyingClub == null)
                throw new ArgumentNullException(player == null ? nameof(player) :
                    sellingClub == null ? nameof(sellingClub) : nameof(buyingClub));

            return ApplyNegotiationFactors(player, sellingClub, buyingClub, date,
                EstimateMarketValue(player, date), GetOverall(player));
        }

        public TransferOffer MakeOffer(string offerId, string playerId, string buyingClubId, long fee, DateTime date, int sellOnPercentage = 0, long addOnBonus = 0)
        {
            EnsureWindow(date);
            Club buyer = GetClub(buyingClubId);
            Club seller = FindOwner(playerId);
            if (seller == null) throw new InvalidOperationException("Player is not currently contracted to a club.");
            if (IsPlayerOnActiveLoan(playerId))
                throw new InvalidOperationException("A player currently out on loan cannot receive a permanent transfer offer.");
            if (seller.Id == buyer.Id) throw new InvalidOperationException("A club cannot buy its own player.");
            Player player = GetPlayer(playerId);
            if (player.Contract.IsExpired(date)) throw new InvalidOperationException("The player's contract has expired; negotiate a free transfer instead.");
            if (!CanAffordTransferCommitment(buyer, fee, player.Contract.WeeklyWage, date))
                throw new InvalidOperationException("Transfer fee or weekly wage budget is already committed to another active offer.");
            var offer = new TransferOffer(offerId, playerId, seller.Id, buyer.Id, fee, date, sellOnPercentage, addOnBonus);
            if (_offers.ContainsKey(offerId)) throw new InvalidOperationException("Offer id already exists.");
            GetClubRelationship(seller.Id, buyer.Id);
            _offers.Add(offerId, offer); return offer;
        }
        public ClubTransferRelationship GetClubRelationship(string firstClubId, string secondClubId)
        {
            if (string.IsNullOrWhiteSpace(firstClubId) || string.IsNullOrWhiteSpace(secondClubId) ||
                firstClubId == secondClubId)
                throw new ArgumentException("Two distinct club IDs are required.");
            GetClub(firstClubId);
            GetClub(secondClubId);
            string key = RelationshipKey(firstClubId, secondClubId);
            ClubTransferRelationship relationship;
            if (!_clubRelationships.TryGetValue(key, out relationship))
            {
                relationship = new ClubTransferRelationship(firstClubId, secondClubId);
                _clubRelationships.Add(key, relationship);
            }
            return relationship;
        }

        public int ProcessContingentTransferPayments(DateTime date)
        {
            int paid = 0;
            foreach (ContingentTransferPayment payment in _contingentPayments
                .Where(item => item.Status == ContingentTransferPaymentStatus.Pending)
                .OrderBy(item => item.TransferDate).ThenBy(item => item.Id, StringComparer.Ordinal).ToList())
            {
                if (!_world.Players.TryGetValue(payment.PlayerId, out Player player) ||
                    date.Date < payment.TransferDate.Date ||
                    !payment.IsDue(player.CareerHistory.MatchesPlayed))
                    continue;
                Club buyer = GetClub(payment.BuyingClubId);
                Club seller = GetClub(payment.SellingClubId);
                if (!buyer.Finances.CanAffordTransfer(payment.Amount)) continue;
                string transactionId = "contingent_" + payment.Id;
                var buyerExpense = new FinancialTransaction(transactionId + "_out", date,
                    FinancialTransactionType.TransferExpense, payment.Amount,
                    "Appearance milestone transfer add-on: " + player.FullName);
                var sellerIncome = new FinancialTransaction(transactionId + "_in", date,
                    FinancialTransactionType.TransferIncome, payment.Amount,
                    "Appearance milestone transfer add-on: " + player.FullName);
                // Both ledgers must be able to accept their side before either one changes.
                // In particular, a seller balance/transfer-budget overflow must not leave
                // the buyer charged while the obligation remains pending.
                if (!buyer.Finances.CanRecord(buyerExpense) || !seller.Finances.CanRecord(sellerIncome))
                    continue;
                buyer.Finances.Record(buyerExpense);
                seller.Finances.Record(sellerIncome);
                payment.MarkPaid();
                paid++;
            }
            return paid;
        }

        public void RestoreContingentPayments(IEnumerable<ContingentTransferPayment> payments)
        {
            if (payments == null) throw new ArgumentNullException(nameof(payments));
            var restored = payments.ToList();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ContingentTransferPayment payment in restored)
                if (payment == null || !_world.Players.ContainsKey(payment.PlayerId) ||
                    !_world.Clubs.ContainsKey(payment.BuyingClubId) ||
                    !_world.Clubs.ContainsKey(payment.SellingClubId) || !ids.Add(payment.Id))
                    throw new FormatException("Restored contingent transfer payments contain invalid or duplicate entries.");
            _contingentPayments.Clear();
            _contingentPayments.AddRange(restored);
        }

        public void RestoreClubRelationships(IEnumerable<ClubTransferRelationship> relationships)
        {
            if (relationships == null) throw new ArgumentNullException(nameof(relationships));
            var restored = relationships.ToList();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (ClubTransferRelationship relationship in restored)
            {
                if (relationship == null || !_world.Clubs.ContainsKey(relationship.FirstClubId) ||
                    !_world.Clubs.ContainsKey(relationship.SecondClubId) ||
                    !keys.Add(RelationshipKey(relationship.FirstClubId, relationship.SecondClubId)))
                    throw new FormatException("Restored club relationships contain invalid or duplicate entries.");
            }
            _clubRelationships.Clear();
            foreach (ClubTransferRelationship relationship in restored)
                _clubRelationships.Add(RelationshipKey(relationship.FirstClubId, relationship.SecondClubId), relationship);
        }

        private static string RelationshipKey(string firstClubId, string secondClubId) =>
            string.CompareOrdinal(firstClubId, secondClubId) <= 0
                ? firstClubId + "|" + secondClubId : secondClubId + "|" + firstClubId;

        public void RestoreOffers(IEnumerable<TransferOffer> offers)
        {
            if (offers == null) throw new ArgumentNullException(nameof(offers));
            var restored = offers.ToList();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TransferOffer offer in restored)
            {
                if (offer == null || string.IsNullOrWhiteSpace(offer.Id) ||
                    !_world.Players.ContainsKey(offer.PlayerId) ||
                    !_world.Clubs.ContainsKey(offer.SellingClubId) ||
                    !_world.Clubs.ContainsKey(offer.BuyingClubId) ||
                    offer.SellingClubId == offer.BuyingClubId || !ids.Add(offer.Id))
                    throw new FormatException("Restored transfer market contains an invalid or duplicate offer.");
            }
            _offers.Clear();
            _completedTransfers.Clear();
            foreach (TransferOffer offer in restored)
            {
                _offers.Add(offer.Id, offer);
                if (offer.Status == TransferOfferStatus.Completed)
                    _completedTransfers.Add(offer.Id);
            }
        }

        public void AcceptOffer(string offerId)
        {
            TransferOffer offer = GetOffer(offerId);
            offer.Accept();
            GetClubRelationship(offer.SellingClubId, offer.BuyingClubId).RecordOfferAccepted();
        }
        public void RejectOffer(string offerId)
        {
            TransferOffer offer = GetOffer(offerId);
            offer.Reject();
            GetClubRelationship(offer.SellingClubId, offer.BuyingClubId).RecordOfferRejected();
        }
        public void CompleteTransfer(string offerId, ClubTeamType destinationTeam, DateTime date)
        {
            TransferOffer offer = GetOffer(offerId);
            if (offer.Status != TransferOfferStatus.Accepted) throw new InvalidOperationException("The selling club must accept the offer first.");
            bool offerWasMadeInWindow = TransferWindow.Summer(offer.OfferDate.Year).IsOpen(offer.OfferDate) ||
                TransferWindow.Winter(offer.OfferDate.Year).IsOpen(offer.OfferDate);
            if (!offerWasMadeInWindow || date.Date < offer.OfferDate || date.Date > offer.OfferDate.AddDays(7))
                throw new InvalidOperationException("The accepted offer is no longer within its completion period.");
            if (_completedTransfers.Contains(offer.Id)) throw new InvalidOperationException("Transfer already completed.");
            Club buyer = GetClub(offer.BuyingClubId); Club seller = GetClub(offer.SellingClubId);
            Player player = GetPlayer(offer.PlayerId);
            if (FindOwner(player.Id)?.Id != seller.Id) throw new InvalidOperationException("Player no longer belongs to the selling club.");
            if (player.Contract.IsExpired(date))
                throw new InvalidOperationException("The player's contract expired before the transfer could be completed.");
            if (!buyer.Finances.CanAffordWeeklyWage(player.Contract.WeeklyWage))
                throw new InvalidOperationException("Buying club can no longer afford this player's weekly wage.");
            ValidateDestinationSquad(buyer, destinationTeam, player);

            // The sell-on clause belongs to the club that sold the player to the
            // current owner. It is triggered once, on the current owner's next sale.
            PlayerTransferRecord previousTransfer = player.TransferHistory.LastOrDefault();
            Club sellOnBeneficiary = previousTransfer != null &&
                previousTransfer.ToClubId == seller.Id && previousTransfer.SellOnPercentage > 0
                    ? GetClub(previousTransfer.FromClubId) : null;
            long sellOnAmount = sellOnBeneficiary == null || sellOnBeneficiary.Id == buyer.Id
                ? 0
                : (long)decimal.Floor((decimal)offer.Fee * previousTransfer.SellOnPercentage / 100m);
            long totalTransferOutflow;
            try { totalTransferOutflow = checked(offer.Fee + sellOnAmount); }
            catch (OverflowException)
            {
                throw new InvalidOperationException("The transfer fee and sell-on payment exceed the supported financial limit.");
            }
            if (!buyer.Finances.CanAffordTransfer(totalTransferOutflow))
                throw new InvalidOperationException("Buying club cannot afford the transfer fee and the sell-on payment together.");

            // If the previous seller is also the current seller, combine both incomes
            // into one ledger entry so overflow checks cover their full combined value.
            long currentSellerIncome = sellOnBeneficiary != null && sellOnBeneficiary.Id == seller.Id
                ? totalTransferOutflow : offer.Fee;
            string transactionBase = "transfer_" + offer.Id;
            var buyerExpense = new FinancialTransaction(transactionBase + "_out", date,
                FinancialTransactionType.TransferExpense, totalTransferOutflow,
                sellOnAmount > 0 ? "Transfer and sell-on: " + player.FullName : "Transfer: " + player.FullName);
            var sellerIncome = new FinancialTransaction(transactionBase + "_in", date,
                FinancialTransactionType.TransferIncome, currentSellerIncome, "Transfer: " + player.FullName);
            FinancialTransaction sellOnIncome = sellOnAmount > 0 && sellOnBeneficiary.Id != seller.Id
                ? new FinancialTransaction("sellon_" + offer.Id + "_in", date,
                    FinancialTransactionType.TransferIncome, sellOnAmount,
                    "Sell-on clause: " + player.FullName)
                : null;
            if (!buyer.Finances.CanRecord(buyerExpense) || !seller.Finances.CanRecord(sellerIncome) ||
                (sellOnIncome != null && !sellOnBeneficiary.Finances.CanRecord(sellOnIncome)))
                throw new InvalidOperationException("All clubs involved must be able to record the transfer and sell-on payment before completion.");
            buyer.Finances.Record(buyerExpense);
            seller.Finances.Record(sellerIncome);
            if (sellOnIncome != null) sellOnBeneficiary.Finances.Record(sellOnIncome);
            seller.Squads.RemovePlayer(player.Id);
            buyer.Squads.AddPlayer(destinationTeam, player);
            player.TransferContract(date, new DateTime(date.Year + 3, date.Month, Math.Min(date.Day, DateTime.DaysInMonth(date.Year + 3, date.Month))),
                player.Contract.WeeklyWage);
            player.RecordTransfer(new PlayerTransferRecord(date, seller.Id, buyer.Id, offer.Fee, player.Contract.WeeklyWage,
                offer.SellOnPercentage, offer.AddOnBonus));
            offer.Complete(); _completedTransfers.Add(offer.Id);
            if (offer.AddOnBonus > 0)
                _contingentPayments.Add(new ContingentTransferPayment(
                    "addon_" + offer.Id, player.Id, buyer.Id, seller.Id, date,
                    offer.AddOnBonus, player.CareerHistory.MatchesPlayed, 20));
            GetClubRelationship(offer.SellingClubId, offer.BuyingClubId).RecordTransferCompleted();
            RecalculateWages(buyer); RecalculateWages(seller);
        }
        /// <summary>Assesses whether a contracted player may be receptive to leaving their current club.</summary>
        public PlayerTransferDesireAssessment AssessPlayerTransferDesire(
            string playerId, DateTime assessmentDate)
        {
            Player player = GetPlayer(playerId);
            Club currentClub = FindOwner(playerId);
            if (currentClub == null)
                throw new InvalidOperationException("A free agent has no current club to assess transfer desire against.");
            return PlayerTransferDesireAssessment.Evaluate(currentClub, player, assessmentDate);
        }

        /// <summary>Evaluates a proposed player contract without changing the player's current contract.</summary>
        public static PlayerContractOfferAssessment AssessPlayerContractOffer(
            Player player, long offeredWeeklyWage, DateTime offerDate,
            DateTime offeredEndDate, bool offeredByCurrentClub)
        {
            return PlayerContractOfferAssessment.Evaluate(player, offeredWeeklyWage,
                offerDate, offeredEndDate, offeredByCurrentClub);
        }

        /// <summary>
        /// Negotiates a renewal with an existing player. A rejected offer leaves the
        /// current contract and club finances unchanged.
        /// </summary>
        public PlayerContractOfferAssessment NegotiateContractRenewal(string clubId,
            string playerId, DateTime date, DateTime newEndDate, long offeredWeeklyWage)
        {
            Club club = GetClub(clubId);
            Player player = GetPlayer(playerId);
            LoanAgreement activeLoan = GetActiveLoan(playerId);
            string permanentClubId = activeLoan == null ? FindOwner(playerId)?.Id : activeLoan.ParentClubId;
            if (permanentClubId != clubId)
                throw new InvalidOperationException("Only the player's permanent parent club may negotiate a renewal.");
            if (player.Contract.IsExpired(date))
                throw new InvalidOperationException("An expired contract cannot be renewed; sign the player as a free agent instead.");
            if (newEndDate.Date <= player.Contract.EndDate.Date)
                throw new ArgumentException("A renewal must extend the player's current contract.", nameof(newEndDate));

            PlayerTransferDesireAssessment desire = PlayerTransferDesireAssessment.Evaluate(club, player, date);
            bool approvedTransferRequest = HasApprovedTransferRequest(playerId, date);
            PlayerContractOfferAssessment assessment = PlayerContractOfferAssessment.Evaluate(
                player, offeredWeeklyWage, date, newEndDate, true,
                desire.InterestScore, approvedTransferRequest);
            if (assessment.IsAcceptable)
                RenewContract(clubId, playerId, date, newEndDate, offeredWeeklyWage);
            return assessment;
        }

        public void RenewContract(string clubId, string playerId, DateTime date, DateTime newEndDate, long newWeeklyWage)
        {
            Club club = GetClub(clubId);
            Player player = GetPlayer(playerId);
            LoanAgreement activeLoan = GetActiveLoan(playerId);
            string permanentClubId = activeLoan == null ? FindOwner(playerId)?.Id : activeLoan.ParentClubId;
            if (permanentClubId != clubId)
                throw new InvalidOperationException("Only the player's permanent parent club may renew the contract.");
            if (player.Contract.IsExpired(date))
                throw new InvalidOperationException("An expired contract cannot be renewed; sign the player as a free agent instead.");
            if (newEndDate.Date <= date.Date)
                throw new ArgumentException("A renewed contract must remain valid after the renewal date.", nameof(newEndDate));
            long increase = Math.Max(0, newWeeklyWage - player.Contract.WeeklyWage);
            if (!club.Finances.CanAffordWeeklyWage(increase))
                throw new InvalidOperationException("The new contract exceeds the weekly wage budget.");
            if (activeLoan != null &&
                !GetClub(activeLoan.BorrowingClubId).Finances.CanAffordWeeklyWage(Math.Max(0, newWeeklyWage - player.Contract.WeeklyWage)))
                throw new InvalidOperationException("The borrowing club cannot afford the renewed weekly wage.");
            player.Contract.Renew(newEndDate, newWeeklyWage);
            if (activeLoan == null) RecalculateWages(club);
            else
            {
                RecalculateWages(GetClub(activeLoan.BorrowingClubId));
                RecalculateWages(club);
            }
        }

        public IReadOnlyList<Player> ProcessExpiredContracts(DateTime date)
        {
            var expired = new List<Player>();
            foreach (Club club in _world.Clubs.Values)
            {
                List<Player> players = club.Squads.GetAllPlayers()
                    .Where(player => player.Contract.IsExpired(date)).ToList();
                foreach (Player player in players)
                {
                    club.Squads.RemovePlayer(player.Id);
                    _world.RegisterFreeAgent(player);
                    player.RecordTransfer(new PlayerTransferRecord(date, club.Id, null, 0, player.Contract.WeeklyWage));
                    expired.Add(player);
                }
                RecalculateWages(club);
            }
            return expired.AsReadOnly();
        }

        public void ReleasePlayer(string clubId, string playerId, DateTime date)
        {
            Club club = GetClub(clubId); Player player = GetPlayer(playerId);
            if (FindOwner(playerId)?.Id != clubId || IsPlayerOnActiveLoan(playerId))
                throw new InvalidOperationException("A loaned player cannot be released by the borrowing club.");
            club.Squads.RemovePlayer(playerId);
            _world.RegisterFreeAgent(player);
            player.RecordTransfer(new PlayerTransferRecord(date, clubId, null, 0, player.Contract.WeeklyWage));
            RecalculateWages(club);
        }
        public void SignFreeAgent(string playerId, string clubId, ClubTeamType team, DateTime date, long weeklyWage)
        {
            SignFreeAgent(playerId, clubId, team, date, date.AddYears(2), weeklyWage);
        }

        public void SignFreeAgent(string playerId, string clubId, ClubTeamType team,
            DateTime date, DateTime contractEndDate, long weeklyWage)
        {
            EnsureWindow(date);
            if (!_world.FreeAgents.TryGetValue(playerId, out Player player)) throw new InvalidOperationException("Player is not a free agent.");
            Club club = GetClub(clubId);
            if (FindOwner(playerId) != null)
                throw new InvalidOperationException("A registered free agent cannot already belong to a club.");
            if (contractEndDate.Date <= date.Date)
                throw new ArgumentException("The new contract must end after its start date.", nameof(contractEndDate));
            if (!club.Finances.CanAffordWeeklyWage(weeklyWage)) throw new InvalidOperationException("Weekly wage budget exceeded.");
            ValidateDestinationSquad(club, team, player);
            club.Squads.AddPlayer(team, player);
            _world.RegisterSignedPlayer(playerId);
            player.TransferContract(date, contractEndDate, weeklyWage);
            player.RecordTransfer(new PlayerTransferRecord(date, null, clubId, 0, weeklyWage));
            RecalculateWages(club);
        }

        /// <summary>
        /// Lets a free agent assess the proposed wage and contract length. The player
        /// is registered only when the offer meets their expectations and club budget.
        /// </summary>
        public PlayerContractOfferAssessment NegotiateFreeAgentSigning(string playerId,
            string clubId, ClubTeamType team, DateTime date, DateTime contractEndDate,
            long offeredWeeklyWage)
        {
            if (!_world.FreeAgents.TryGetValue(playerId, out Player player))
                throw new InvalidOperationException("Player is not a free agent.");
            PlayerContractOfferAssessment assessment = AssessPlayerContractOffer(
                player, offeredWeeklyWage, date, contractEndDate, false);
            if (assessment.IsAcceptable)
                SignFreeAgent(playerId, clubId, team, date, contractEndDate, offeredWeeklyWage);
            return assessment;
        }
        /// <summary>Returns active contracted players whose contracts expire within the requested number of days.</summary>
        public IReadOnlyList<Player> GetPlayersWithExpiringContracts(DateTime date, int withinDays = 180)
        {
            if (withinDays < 0) throw new ArgumentOutOfRangeException(nameof(withinDays));
            DateTime deadline = date.Date.AddDays(withinDays);
            return _world.Clubs.Values
                .SelectMany(club => club.Squads.GetAllPlayers())
                .Where(player => player.IsActive && !player.Contract.IsExpired(date) &&
                    player.Contract.EndDate.Date <= deadline)
                .OrderBy(player => player.Contract.RemainingDays(date))
                .ThenBy(player => player.FullName, StringComparer.Ordinal)
                .ToList().AsReadOnly();
        }

        public IReadOnlyList<Player> GetContractedPlayersAvailable(DateTime date)
        {
            return _world.Players.Values.Where(player => player.IsActive &&
                !_world.FreeAgents.ContainsKey(player.Id) && !IsPlayerOnActiveLoan(player.Id) &&
                !player.Contract.IsExpired(date))
                .OrderByDescending(player => EstimateMarketValue(player, date)).ToList().AsReadOnly();
        }

        public static long EstimateMarketValue(Player player) => EstimateMarketValue(player, DateTime.UtcNow);

        /// <summary>Estimates a player's value using only the ability and development ranges in a club's scouting report.</summary>
        public static long EstimateScoutedMarketValue(Player player, ScoutingReport report, DateTime valuationDate)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (!string.Equals(player.Id, report.PlayerId, StringComparison.Ordinal))
                throw new ArgumentException("The scouting report belongs to a different player.", nameof(report));
            if (report.ReportDate > valuationDate.Date)
                throw new ArgumentException("A future scouting report cannot be used for a valuation.", nameof(report));

            int estimatedAbility = (report.EstimatedAbilityMin + report.EstimatedAbilityMax) / 2;
            int estimatedDevelopment = (report.EstimatedDevelopmentMin + report.EstimatedDevelopmentMax) / 2;
            int estimatedPotential = Math.Min(100, estimatedAbility + estimatedDevelopment);
            return CalculateMarketValue(player, valuationDate, estimatedAbility, estimatedPotential,
                report.CareerAverageRating, report.CareerAppearances,
                report.RecentFormRating, report.RecentFormMatchCount);
        }

        /// <summary>Returns a low, central and high valuation so the club can see how uncertain its scouting estimate is.</summary>
        public static ScoutedMarketValueRange EstimateScoutedMarketValueRange(
            Player player, ScoutingReport report, DateTime valuationDate)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (!string.Equals(player.Id, report.PlayerId, StringComparison.Ordinal))
                throw new ArgumentException("The scouting report belongs to a different player.", nameof(report));
            if (report.ReportDate > valuationDate.Date)
                throw new ArgumentException("A future scouting report cannot be used for a valuation.", nameof(report));

            int ageUncertainty = report.GetAgeUncertainty(valuationDate);
            int abilityMin = Math.Max(1, report.EstimatedAbilityMin - ageUncertainty);
            int abilityMax = Math.Min(100, report.EstimatedAbilityMax + ageUncertainty);
            int developmentMin = Math.Max(1, report.EstimatedDevelopmentMin - ageUncertainty);
            int developmentMax = Math.Min(100, report.EstimatedDevelopmentMax + ageUncertainty);
            int abilityEstimate = (abilityMin + abilityMax) / 2;
            int potentialMin = Math.Min(100, abilityMin + developmentMin);
            int potentialMax = Math.Min(100, abilityMax + developmentMax);
            int potentialEstimate = Math.Min(100,
                abilityEstimate + (developmentMin + developmentMax) / 2);

            long minimum = CalculateMarketValue(player, valuationDate, abilityMin, potentialMin,
                report.CareerAverageRating, report.CareerAppearances,
                report.RecentFormRating, report.RecentFormMatchCount);
            long estimated = CalculateMarketValue(player, valuationDate, abilityEstimate, potentialEstimate,
                report.CareerAverageRating, report.CareerAppearances,
                report.RecentFormRating, report.RecentFormMatchCount);
            long maximum = CalculateMarketValue(player, valuationDate, abilityMax, potentialMax,
                report.CareerAverageRating, report.CareerAppearances,
                report.RecentFormRating, report.RecentFormMatchCount);
            return new ScoutedMarketValueRange(minimum, estimated, Math.Max(estimated, maximum));
        }

        /// <summary>Calculates a negotiation threshold from the club's own scouting assessment.</summary>
        public static long EstimateMinimumAcceptedFee(Player player, Club sellingClub, Club buyingClub,
            DateTime date, ScoutingReport report)
        {
            if (player == null || sellingClub == null || buyingClub == null)
                throw new ArgumentNullException(player == null ? nameof(player) :
                    sellingClub == null ? nameof(sellingClub) : nameof(buyingClub));
            long marketValue = EstimateScoutedMarketValue(player, report, date);
            int assessedAbility = (report.EstimatedAbilityMin + report.EstimatedAbilityMax) / 2;
            return ApplyNegotiationFactors(player, sellingClub, buyingClub, date,
                marketValue, assessedAbility);
        }

        public static long EstimateMarketValue(Player player, DateTime valuationDate)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));

            PlayerDevelopmentProfile profile = player.DevelopmentProfile;
            int potential = (profile.PacePotential + profile.ShootingPotential +
                profile.PassingPotential + profile.TechniquePotential + profile.DefendingPotential +
                profile.PhysicalPotential + profile.StaminaPotential) / 7;
            return CalculateMarketValue(player, valuationDate, GetOverall(player), potential);
        }
        private static long CalculateMarketValue(Player player, DateTime valuationDate,
            int ability, int potential, decimal? assessedAverageRating = null,
            int assessedAppearances = -1, decimal? assessedRecentFormRating = null,
            int assessedRecentFormMatches = -1)
        {
            // Age curves reflect both peak performance years and resale horizon.
            // Young elite players command a major premium; established veterans
            // remain valuable, but their shorter resale window materially reduces fees.
            double ageFactor = player.Age < 20 ? 1.65 : player.Age < 23 ? 1.45 :
                player.Age < 26 ? 1.20 : player.Age < 29 ? 1.0 :
                player.Age < 31 ? 0.78 : player.Age < 33 ? 0.62 :
                player.Age < 35 ? 0.45 : 0.30;
            int remainingMonths = player.Contract.RemainingDays(valuationDate) / 30;
            double contractFactor = 0.6 + Math.Min(36, remainingMonths) / 60.0;
            int potentialGap = Math.Max(0, potential - ability);
            double potentialFactor = 1.0 + Math.Min(25, potentialGap) * 0.004;

            int performanceAppearances = assessedAppearances >= 0
                ? assessedAppearances : player.CareerHistory.MatchesPlayed;
            decimal averageRating = assessedAverageRating ??
                player.CareerHistory.AverageRating;
            decimal recentFormRating = assessedRecentFormRating ??
                player.CareerHistory.RecentFormRating;
            int recentFormMatches = assessedRecentFormMatches >= 0
                ? assessedRecentFormMatches : player.CareerHistory.RecentFormMatchCount;
            double performanceFactor = 1.0;
            if (performanceAppearances >= 10 || recentFormMatches >= 3)
            {
                double performanceRating = (double)averageRating;
                if (performanceAppearances >= 10 && recentFormMatches >= 3)
                    performanceRating = performanceRating * 0.7 + (double)recentFormRating * 0.3;
                else if (recentFormMatches >= 3)
                    performanceRating = (double)recentFormRating;
                double ratingDelta = performanceRating - 7.0;
                performanceFactor = Math.Max(0.85, Math.Min(1.15, 1.0 + ratingDelta * 0.05));
            }

            // Football valuations rise non-linearly at the top end: a small OVR
            // difference between an established star and an average professional
            // should represent a much larger transfer-fee difference.
            double abilityRatio = Math.Max(0.05, Math.Min(1.25, ability / 80.0));
            // 80 OVR is a strong professional baseline; the steep exponent makes
            // world-class 90-100 OVR players exponentially rarer and more expensive.
            double abilityValue = 25000000.0 * Math.Pow(abilityRatio, 8.5);

            // Generated wages also encode the financial level of the player's current
            // competition. Use a bounded wage-to-ability ratio so lower-division players
            // do not inherit top-flight transfer prices solely from their attributes.
            double referenceWeeklyWage = 200.0 + ability * 30.0;
            double wageLevelRatio = Math.Max(0.05,
                player.Contract.WeeklyWage / referenceWeeklyWage);
            double wageLevelFactor = Math.Max(0.25, Math.Min(1.5, Math.Sqrt(wageLevelRatio)));

            return Math.Max(1000, (long)(abilityValue * wageLevelFactor * ageFactor *
                contractFactor * potentialFactor * performanceFactor));
        }

        private static long ApplyNegotiationFactors(Player player, Club sellingClub,
            Club buyingClub, DateTime date, long marketValue, int assessedAbility)
        {
            int playerOverall = assessedAbility;
            double squadAverage = sellingClub.Squads.GetAllPlayers()
                .Where(item => item.Id != player.Id)
                .Select(GetOverall).DefaultIfEmpty(playerOverall).Average();
            double importanceFactor = playerOverall >= squadAverage + 8 ? 1.25 :
                playerOverall >= squadAverage + 3 ? 1.12 : 0.92;
            int remainingDays = player.Contract.RemainingDays(date);
            double contractFactor = remainingDays < 365 ? 0.85 : remainingDays < 730 ? 0.95 : 1.0;
            double ageFactor = player.Age >= 32 ? 0.90 : player.Age >= 30 ? 0.96 : 1.0;
            double requiredFee = marketValue * importanceFactor * contractFactor * ageFactor;
            ClubStaffMember buyerDirector = buyingClub.Staff.Best(StaffRole.DirectorOfFootball);
            ClubStaffMember sellerDirector = sellingClub.Staff.Best(StaffRole.DirectorOfFootball);
            if (buyerDirector != null) requiredFee *= 1.0 - (buyerDirector.Quality * 0.0008);
            if (sellerDirector != null) requiredFee *= 1.0 + (sellerDirector.Quality * 0.0005);
            return Math.Max(1000, (long)requiredFee);
        }

        private static void ValidateDestinationSquad(Club club, ClubTeamType team, Player player)
        {
            if (!Enum.IsDefined(typeof(ClubTeamType), team))
                throw new ArgumentOutOfRangeException(nameof(team));
            if (team == ClubTeamType.BTeam && !club.Squads.IsBTeamUnlocked)
                throw new InvalidOperationException("The buying club has not unlocked a B-team.");
            int capacity = team == ClubTeamType.FirstTeam ? 28 : 25;
            if (club.Squads.GetPlayers(team).Count >= capacity)
                throw new InvalidOperationException("The destination squad is full.");
            if ((team == ClubTeamType.FirstTeam || team == ClubTeamType.BTeam) && player.Age < 15)
                throw new InvalidOperationException("Player is too young for a senior squad.");
            if (team == ClubTeamType.U15 && (player.Age < 12 || player.Age >= 16))
                throw new InvalidOperationException("Player does not meet U15 age rules.");
            if (team == ClubTeamType.U19 && (player.Age < 14 || player.Age >= 20))
                throw new InvalidOperationException("Player does not meet U19 age rules.");
        }

        private void EnsureWindow(DateTime date)
        {
            int year = date.Year;
            if (!TransferWindow.Summer(year).IsOpen(date) && !TransferWindow.Winter(year).IsOpen(date))
                throw new InvalidOperationException("The transfer market is closed.");
        }
        private Club GetClub(string id) => _world.TryGetClub(id, out Club club) ? club : throw new KeyNotFoundException("Club not found: " + id);
        private Player GetPlayer(string id) => _world.Players.TryGetValue(id, out Player player) ? player : throw new KeyNotFoundException("Player not found: " + id);
        private TransferOffer GetOffer(string id) => _offers.TryGetValue(id, out TransferOffer offer) ? offer : throw new KeyNotFoundException("Offer not found.");
        private Club FindOwner(string playerId) => _world.Clubs.Values.FirstOrDefault(club => club.Squads.GetAllPlayers().Any(player => player.Id == playerId));

        /// <summary>
        /// Reserves cash, transfer budget and weekly wage capacity for every live incoming
        /// offer. Pending negotiations are commitments even before a fee reaches the ledger.
        /// </summary>
        private bool CanAffordTransferCommitment(Club buyer, long fee, long weeklyWage,
            DateTime date, string excludedOfferId = null)
        {
            if (buyer == null || fee < 0 || weeklyWage < 0) return false;
            long reservedFees = 0;
            long reservedWeeklyWages = 0;
            foreach (TransferOffer offer in _offers.Values)
            {
                if (offer.BuyingClubId != buyer.Id ||
                    (offer.Status != TransferOfferStatus.Pending &&
                     offer.Status != TransferOfferStatus.Accepted) ||
                    offer.Id == excludedOfferId ||
                    date.Date > offer.OfferDate.Date.AddDays(7))
                    continue;

                reservedFees = checked(reservedFees + offer.Fee);
                if (_world.Players.TryGetValue(offer.PlayerId, out Player committedPlayer))
                    reservedWeeklyWages = checked(reservedWeeklyWages +
                        committedPlayer.Contract.WeeklyWage);
            }

            long availableBalance = buyer.Finances.Balance - reservedFees;
            long availableTransferBudget = buyer.Finances.TransferBudget - reservedFees;
            long availableWeeklyWageBudget = buyer.Finances.WeeklyWageBudget -
                buyer.Finances.WeeklyWageTotal - reservedWeeklyWages;
            return availableBalance >= 0 && availableTransferBudget >= 0 &&
                availableWeeklyWageBudget >= 0 && fee <= availableBalance &&
                fee <= availableTransferBudget && weeklyWage <= availableWeeklyWageBudget;
        }

        private void RecalculateWages(Club club) => club.Finances.SetPlayerWages(club.Squads.GetAllPlayers().Sum(player => player.Contract.WeeklyWage));
    }

    public sealed class ScoutedMarketValueRange
    {
        public long Minimum { get; }
        public long Estimated { get; }
        public long Maximum { get; }

        internal ScoutedMarketValueRange(long minimum, long estimated, long maximum)
        {
            if (minimum < 0 || estimated < minimum || maximum < estimated)
                throw new ArgumentOutOfRangeException(nameof(minimum));
            Minimum = minimum;
            Estimated = estimated;
            Maximum = maximum;
        }
    }
}
