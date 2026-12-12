using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Tactiqon.Application.Transfers;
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

        public static TransferMarketSaveSnapshot Capture(TransferMarket market)
        {
            if (market == null) throw new ArgumentNullException(nameof(market));
            var snapshot = new TransferMarketSaveSnapshot
            {
                Offers = market.Offers.OrderBy(offer => offer.Id, StringComparer.Ordinal)
                    .Select(OfferData.Capture).ToArray()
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
        }

        public TransferMarket Restore(GeneratedFootballWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            Validate();
            var restoredOffers = Offers.Select(offer => offer.Restore()).ToArray();
            TransferMarket market = TransferMarket.ForWorld(world);
            market.RestoreOffers(restoredOffers);
            return market;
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
