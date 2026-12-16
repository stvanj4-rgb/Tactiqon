using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Tactiqon.Application.Transfers;
using Tactiqon.Application.Seasons;
using Tactiqon.Domain;
using Tactiqon.Domain.Transfers;
using UnityEngine;

namespace Tactiqon.Application.Career
{
    /// <summary>Persistent state of all transfer negotiations in a career.</summary>
    [Serializable]
    public sealed class TransferMarketSaveSnapshot
    {
        public int SchemaVersion = 1;
        public OfferData[] Offers;
        public ClubRelationshipData[] ClubRelationships;
        public LoanData[] Loans;
        public PlayerRequestData[] PlayerRequests;
        public ContingentPaymentData[] ContingentPayments;

        public static TransferMarketSaveSnapshot Capture(TransferMarket market)
        {
            if (market == null) throw new ArgumentNullException(nameof(market));
            var snapshot = new TransferMarketSaveSnapshot
            {
                Offers = market.Offers.OrderBy(offer => offer.Id, StringComparer.Ordinal)
                    .Select(OfferData.Capture).ToArray(),
                ClubRelationships = market.ClubRelationships.Select(ClubRelationshipData.Capture).ToArray(),
                Loans = market.Loans.OrderBy(loan => loan.Id, StringComparer.Ordinal)
                    .Select(LoanData.Capture).ToArray(),
                PlayerRequests = market.PlayerRequests.OrderBy(request => request.Id, StringComparer.Ordinal)
                    .Select(PlayerRequestData.Capture).ToArray(),
                ContingentPayments = market.ContingentPayments.OrderBy(payment => payment.Id, StringComparer.Ordinal)
                    .Select(ContingentPaymentData.Capture).ToArray()
            };
            snapshot.Validate();
            return snapshot;
        }

        public string ToJson()
        {
            Validate();
            return JsonUtility.ToJson(this, false);
        }

        public static TransferMarketSaveSnapshot FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Transfer market snapshot JSON is empty.", nameof(json));
            TransferMarketSaveSnapshot snapshot;
            try { snapshot = JsonUtility.FromJson<TransferMarketSaveSnapshot>(json); }
            catch (Exception exception) { throw new FormatException("Transfer market snapshot JSON is invalid.", exception); }
            if (snapshot == null) throw new FormatException("Transfer market snapshot is empty.");
            snapshot.Validate();
            return snapshot;
        }

        public void Validate( FootballWorldSaveSnapshot world = null)
        {
            if (SchemaVersion != 1)
                throw new NotSupportedException("Unsupported transfer market snapshot schema version: " + SchemaVersion);
            if (Offers == null)
                throw new FormatException("Transfer market snapshot is missing its offer list.");

            var offerIds = new HashSet<string>(StringComparer.Ordinal);
            var playerIds = new HashSet<string>(StringComparer.Ordinal);
            var clubIds = new HashSet<string>(StringComparer.Ordinal);
            if (world != null)
            {
                foreach (PlayerSaveSnapshot player in world.ActivePlayers) playerIds.Add(player.Id);
                foreach (PlayerSaveSnapshot player in world.RetiredPlayers) playerIds.Add(player.Id);
                foreach (FootballWorldSaveSnapshot.ClubData club in world.Clubs) clubIds.Add(club.Id);
            }

            foreach (OfferData offer in Offers)
            {
                if (offer == null) throw new FormatException("Transfer market snapshot contains an empty offer.");
                offer.Validate();
                if (!offerIds.Add(offer.Id))
                    throw new FormatException("Transfer market snapshot contains duplicate offer IDs.");
                if (world != null && (!playerIds.Contains(offer.PlayerId) ||
                    !clubIds.Contains(offer.SellingClubId) || !clubIds.Contains(offer.BuyingClubId)))
                    throw new FormatException("Transfer offer references a player or club missing from the saved world.");
            }

            var contingentPaymentIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ContingentPaymentData payment in ContingentPayments ?? Array.Empty<ContingentPaymentData>())
            {
                if (payment == null) throw new FormatException("Transfer market snapshot contains an empty contingent payment.");
                payment.Validate();
                if (!contingentPaymentIds.Add(payment.Id))
                    throw new FormatException("Transfer market snapshot contains duplicate contingent payment IDs.");
                if (world != null && (!playerIds.Contains(payment.PlayerId) ||
                    !clubIds.Contains(payment.BuyingClubId) || !clubIds.Contains(payment.SellingClubId)))
                    throw new FormatException("Contingent payment references a player or club missing from the saved world.");
            }

            var relationshipKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (ClubRelationshipData relationship in ClubRelationships ?? Array.Empty<ClubRelationshipData>())
            {
                if (relationship == null) throw new FormatException("Transfer market snapshot contains an empty club relationship.");
                relationship.Validate();
                string key = string.CompareOrdinal(relationship.FirstClubId, relationship.SecondClubId) <= 0
                    ? relationship.FirstClubId + "|" + relationship.SecondClubId
                    : relationship.SecondClubId + "|" + relationship.FirstClubId;
                if (!relationshipKeys.Add(key))
                    throw new FormatException("Transfer market snapshot contains duplicate club relationships.");
                if (world != null && (!clubIds.Contains(relationship.FirstClubId) ||
                    !clubIds.Contains(relationship.SecondClubId)))
                    throw new FormatException("Club relationship references a club missing from the saved world.");
            }

            var requestIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRequestData request in PlayerRequests ?? Array.Empty<PlayerRequestData>())
            {
                if (request == null) throw new FormatException("Transfer market snapshot contains an empty player request.");
                request.Validate();
                if (!requestIds.Add(request.Id))
                    throw new FormatException("Transfer market snapshot contains duplicate player request IDs.");
                if (world != null && (!playerIds.Contains(request.PlayerId) || !clubIds.Contains(request.ClubId)))
                    throw new FormatException("Player request references a player or club missing from the saved world.");
            }

            var loanIds = new HashSet<string>(StringComparer.Ordinal);
            var activeLoanPlayers = new HashSet<string>(StringComparer.Ordinal);
            foreach (LoanData loan in Loans ?? Array.Empty<LoanData>())
            {
                if (loan == null) throw new FormatException("Transfer market snapshot contains an empty loan.");
                loan.Validate();
                if (!loanIds.Add(loan.Id) || (loan.Status == (int)LoanAgreementStatus.Active && !activeLoanPlayers.Add(loan.PlayerId)))
                    throw new FormatException("Transfer market snapshot contains duplicate loan IDs or active loans for one player.");
                if (world != null && (!playerIds.Contains(loan.PlayerId) ||
                    !clubIds.Contains(loan.ParentClubId) || !clubIds.Contains(loan.BorrowingClubId)))
                    throw new FormatException("Loan agreement references a player or club missing from the saved world.");
            }
        }

        public TransferMarket Restore(GeneratedFootballWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            Validate();
            var restoredOffers = Offers.Select(offer => offer.Restore()).ToArray();
            TransferMarket market = TransferMarket.ForWorld(world);
            market.RestoreOffers(restoredOffers);
            market.RestoreClubRelationships((ClubRelationships ?? Array.Empty<ClubRelationshipData>())
                .Select(relationship => relationship.Restore()));
            market.RestoreLoans((Loans ?? Array.Empty<LoanData>()).Select(loan => loan.Restore()));
            market.RestorePlayerRequests((PlayerRequests ?? Array.Empty<PlayerRequestData>())
                .Select(request => request.Restore()));
            market.RestoreContingentPayments((ContingentPayments ?? Array.Empty<ContingentPaymentData>())
                .Select(payment => payment.Restore()));
            return market;
        }

        [Serializable]
        public sealed class ClubRelationshipData
        {
            public string FirstClubId, SecondClubId;
            public int Trust, Rivalry, CompletedTransfers, AcceptedOffers, RejectedOffers;

            public static ClubRelationshipData Capture(ClubTransferRelationship relationship) =>
                new ClubRelationshipData
                {
                    FirstClubId = relationship.FirstClubId,
                    SecondClubId = relationship.SecondClubId,
                    Trust = relationship.Trust,
                    Rivalry = relationship.Rivalry,
                    CompletedTransfers = relationship.CompletedTransfers,
                    AcceptedOffers = relationship.AcceptedOffers,
                    RejectedOffers = relationship.RejectedOffers
                };

            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(FirstClubId) || string.IsNullOrWhiteSpace(SecondClubId) ||
                    FirstClubId == SecondClubId || Trust < 0 || Trust > 100 ||
                    Rivalry < 0 || Rivalry > 100 || CompletedTransfers < 0 ||
                    AcceptedOffers < 0 || RejectedOffers < 0 || CompletedTransfers > AcceptedOffers)
                    throw new FormatException("Saved club relationship is invalid.");
            }

            public ClubTransferRelationship Restore()
            {
                Validate();
                return new ClubTransferRelationship(FirstClubId, SecondClubId, Trust, Rivalry,
                    CompletedTransfers, AcceptedOffers, RejectedOffers);
            }
        }

        [Serializable]
        public sealed class PlayerRequestData
        {
            public string Id, PlayerId, ClubId, RequestedOn, PromiseDeadline;
            public int Type, Status, RequestedRole, BaselineMinutes, TargetMinutes, PromisedRole, PromiseSeasonNumber;

            public static PlayerRequestData Capture(PlayerClubRequest request) => new PlayerRequestData
            {
                Id = request.Id,
                PlayerId = request.PlayerId,
                ClubId = request.ClubId,
                Type = (int)request.Type,
                Status = (int)request.Status,
                RequestedRole = (int)request.RequestedRole,
                RequestedOn = request.RequestedOn.ToString("O", CultureInfo.InvariantCulture),
                PromiseDeadline = request.PromiseDeadline.HasValue
                    ? request.PromiseDeadline.Value.ToString("O", CultureInfo.InvariantCulture) : string.Empty,
                BaselineMinutes = request.BaselineMinutes,
                TargetMinutes = request.TargetMinutes,
                PromisedRole = request.PromisedRole.HasValue ? (int)request.PromisedRole.Value : -1,
                PromiseSeasonNumber = request.PromiseSeasonNumber
            };

            public void Validate()
            {
                DateTime requestedOn, deadline;
                bool hasDeadline = !string.IsNullOrWhiteSpace(PromiseDeadline);
                if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(PlayerId) ||
                    string.IsNullOrWhiteSpace(ClubId) ||
                    !Enum.IsDefined(typeof(PlayerClubRequestType), Type) ||
                    !Enum.IsDefined(typeof(PlayerClubRequestStatus), Status) ||
                    !Enum.IsDefined(typeof(PlayerSquadRole), RequestedRole) ||
                    BaselineMinutes < 0 || TargetMinutes < 0 ||
                    !DateTime.TryParse(RequestedOn, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out requestedOn) ||
                    (hasDeadline && (!DateTime.TryParse(PromiseDeadline, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out deadline) || deadline.Date <= requestedOn.Date)) ||
                    PromisedRole < -1 || PromiseSeasonNumber < 0 ||
                    (PromisedRole >= 0 && !Enum.IsDefined(typeof(PlayerSquadRole), PromisedRole)) ||
                    ((PlayerClubRequestStatus)Status == PlayerClubRequestStatus.PromiseActive &&
                        (!hasDeadline || PromiseSeasonNumber < 1 ||
                         ((PlayerClubRequestType)Type == PlayerClubRequestType.MorePlayingTime &&
                            (PromisedRole >= 0 || TargetMinutes <= BaselineMinutes)) ||
                         ((PlayerClubRequestType)Type == PlayerClubRequestType.HigherSquadRole &&
                            (PromisedRole < 0 || PromisedRole >= RequestedRole)) ||
                         (PlayerClubRequestType)Type == PlayerClubRequestType.Transfer)) ||
                    ((PlayerClubRequestStatus)Status != PlayerClubRequestStatus.PromiseActive &&
                        (PromisedRole >= 0 || PromiseSeasonNumber != 0)))
                    throw new FormatException("Saved player request is invalid.");
            }

            public PlayerClubRequest Restore()
            {
                Validate();
                DateTime requestedOn = DateTime.Parse(RequestedOn, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);
                DateTime? deadline = string.IsNullOrWhiteSpace(PromiseDeadline) ? (DateTime?)null :
                    DateTime.Parse(PromiseDeadline, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                return new PlayerClubRequest(Id, PlayerId, ClubId,
                    (PlayerClubRequestType)Type, requestedOn, (PlayerSquadRole)RequestedRole,
                    (PlayerClubRequestStatus)Status, deadline, BaselineMinutes, TargetMinutes,
                    PromisedRole >= 0 ? (PlayerSquadRole?)PromisedRole : null,
                    PromiseSeasonNumber);
            }
        }

        [Serializable]
        public sealed class LoanData
        {
            public string Id, PlayerId, ParentClubId, BorrowingClubId, StartDate, EndDate;
            public int ParentSquadType, Status;
            public long LoanFee;

            public static LoanData Capture(LoanAgreement loan) => new LoanData
            {
                Id = loan.Id, PlayerId = loan.PlayerId, ParentClubId = loan.ParentClubId,
                BorrowingClubId = loan.BorrowingClubId, ParentSquadType = loan.ParentSquadType,
                StartDate = loan.StartDate.ToString("O", CultureInfo.InvariantCulture),
                EndDate = loan.EndDate.ToString("O", CultureInfo.InvariantCulture),
                LoanFee = loan.LoanFee, Status = (int)loan.Status
            };

            public void Validate()
            {
                DateTime start, end;
                if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(PlayerId) ||
                    string.IsNullOrWhiteSpace(ParentClubId) || string.IsNullOrWhiteSpace(BorrowingClubId) ||
                    ParentClubId == BorrowingClubId || LoanFee < 0 ||
                    !Enum.IsDefined(typeof(Tactiqon.Domain.Clubs.ClubTeamType), ParentSquadType) ||
                    !Enum.IsDefined(typeof(LoanAgreementStatus), Status) ||
                    !DateTime.TryParse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out start) ||
                    !DateTime.TryParse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out end) ||
                    end.Date <= start.Date || end.Date > start.Date.AddDays(365))
                    throw new FormatException("Saved loan agreement is invalid.");
            }

            public LoanAgreement Restore()
            {
                Validate();
                var loan = new LoanAgreement(Id, PlayerId, ParentClubId, BorrowingClubId,
                    ParentSquadType,
                    DateTime.Parse(StartDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    DateTime.Parse(EndDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    LoanFee);
                loan.RestoreStatus((LoanAgreementStatus)Status);
                return loan;
            }
        }

        [Serializable]
        public sealed class ContingentPaymentData
        {
            public string Id, PlayerId, BuyingClubId, SellingClubId, TransferDate;
            public long Amount;
            public int BaselineAppearances, RequiredAdditionalAppearances, Status;

            public static ContingentPaymentData Capture(ContingentTransferPayment payment) =>
                new ContingentPaymentData
                {
                    Id = payment.Id, PlayerId = payment.PlayerId,
                    BuyingClubId = payment.BuyingClubId, SellingClubId = payment.SellingClubId,
                    TransferDate = payment.TransferDate.ToString("O", CultureInfo.InvariantCulture),
                    Amount = payment.Amount, BaselineAppearances = payment.BaselineAppearances,
                    RequiredAdditionalAppearances = payment.RequiredAdditionalAppearances,
                    Status = (int)payment.Status
                };

            public void Validate()
            {
                DateTime date;
                if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(PlayerId) ||
                    string.IsNullOrWhiteSpace(BuyingClubId) || string.IsNullOrWhiteSpace(SellingClubId) ||
                    BuyingClubId == SellingClubId || Amount <= 0 || BaselineAppearances < 0 ||
                    RequiredAdditionalAppearances < 1 || RequiredAdditionalAppearances > 100 ||
                    !DateTime.TryParse(TransferDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out date) ||
                    !Enum.IsDefined(typeof(ContingentTransferPaymentStatus), Status))
                    throw new FormatException("Saved contingent transfer payment is invalid.");
            }

            public ContingentTransferPayment Restore()
            {
                Validate();
                var payment = new ContingentTransferPayment(Id, PlayerId, BuyingClubId,
                    SellingClubId, DateTime.Parse(TransferDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind), Amount, BaselineAppearances,
                    RequiredAdditionalAppearances);
                payment.RestoreStatus((ContingentTransferPaymentStatus)Status);
                return payment;
            }
        }

        [Serializable]
        public sealed class OfferData
        {
            public string Id, PlayerId, SellingClubId, BuyingClubId, OfferDate;
            public long Fee, AddOnBonus;
            public int SellOnPercentage, Status;

            public static OfferData Capture(TransferOffer offer) => new OfferData
            {
                Id = offer.Id,
                PlayerId = offer.PlayerId,
                SellingClubId = offer.SellingClubId,
                BuyingClubId = offer.BuyingClubId,
                OfferDate = offer.OfferDate.ToString("O", CultureInfo.InvariantCulture),
                Fee = offer.Fee,
                SellOnPercentage = offer.SellOnPercentage,
                AddOnBonus = offer.AddOnBonus,
                Status = (int)offer.Status
            };

            public void Validate()
            {
                DateTime date;
                if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(PlayerId) ||
                    string.IsNullOrWhiteSpace(SellingClubId) || string.IsNullOrWhiteSpace(BuyingClubId) ||
                    SellingClubId == BuyingClubId || Fee < 0 || SellOnPercentage < 0 ||
                    SellOnPercentage > 100 || AddOnBonus < 0 ||
                    !DateTime.TryParse(OfferDate, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out date) ||
                    !Enum.IsDefined(typeof(TransferOfferStatus), Status))
                    throw new FormatException("Saved transfer offer is invalid.");
            }

            public TransferOffer Restore()
            {
                Validate();
                DateTime date = DateTime.Parse(OfferDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind);
                var offer = new TransferOffer(Id, PlayerId, SellingClubId, BuyingClubId,
                    Fee, date, SellOnPercentage, AddOnBonus);
                offer.RestoreStatus((TransferOfferStatus)Status);
                return offer;
            }
        }
    }
}
