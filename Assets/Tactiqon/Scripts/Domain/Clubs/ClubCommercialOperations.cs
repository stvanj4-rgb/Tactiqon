using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Coordinates stadium, ticketing, supporters, sponsors and matchday income.</summary>
    public sealed class ClubCommercialOperations
    {
        private readonly List<SponsorshipAgreement> _sponsors = new List<SponsorshipAgreement>();
        private readonly HashSet<string> _processedMatches = new HashSet<string>(StringComparer.Ordinal);
        public ClubStadium Stadium { get; }
        public ClubSupporters Supporters { get; }
        public ClubReputation Reputation { get; }
        public IReadOnlyList<SponsorshipAgreement> Sponsors => _sponsors.AsReadOnly();
        public IReadOnlyCollection<MatchdayFinancialReport> MatchdayReports => _reports.AsReadOnly();
        private readonly List<MatchdayFinancialReport> _reports = new List<MatchdayFinancialReport>();

        public ClubCommercialOperations(string clubName, int initialReputation = 35)
        {
            if (string.IsNullOrWhiteSpace(clubName)) throw new ArgumentException("Club name is required.", nameof(clubName));
            Stadium = new ClubStadium(clubName + " Stadium");
            Supporters = new ClubSupporters();
            Reputation = new ClubReputation(initialReputation);
        }

        public void ConfigureForLeagueTier(int tier, int countryStrength)
        {
            if (tier < 1 || tier > 5) throw new ArgumentOutOfRangeException(nameof(tier));
            if (countryStrength < 1 || countryStrength > 100) throw new ArgumentOutOfRangeException(nameof(countryStrength));
            int tierScale = 6 - tier;
            Stadium.SetCapacityForWorldGeneration(6000 + tierScale * 4500 + countryStrength * 80);
            switch (tier)
            {
                case 1: Stadium.SetTicketPrices(20, 42, 13); break;
                case 2: Stadium.SetTicketPrices(14, 29, 9); break;
                case 3: Stadium.SetTicketPrices(10, 21, 6); break;
                case 4: Stadium.SetTicketPrices(7, 15, 4); break;
                case 5: Stadium.SetTicketPrices(4, 9, 3); break;
            }
            Supporters.SetSupporterBase(7000 + tierScale * 5500 + countryStrength * 180);
            Reputation.SetInitialValue(Math.Max(15, countryStrength - (tier - 1) * 8));
        }

        public void AddSponsor(SponsorshipAgreement agreement)
        {
            if (agreement == null) throw new ArgumentNullException(nameof(agreement));
            if (_sponsors.Any(item => item.Id == agreement.Id))
                throw new InvalidOperationException("Sponsor agreement ID already exists.");
            _sponsors.Add(agreement);
        }

        /// <summary>
        /// Renews expired commercial agreements at the start of a new season.
        /// Renewal value follows the club's current reputation, while the existing
        /// brand and performance bonuses are retained. The deterministic yearly ID
        /// makes the operation safe to repeat after save/load.
        /// </summary>
        public int RenewExpiredSponsorships(DateTime seasonStartDate)
        {
            DateTime start = seasonStartDate.Date;
            int renewed = 0;
            double reputationFactor = Math.Max(0.80,
                Math.Min(1.25, 1.0 + (Reputation.Value - 50) * 0.003));
            foreach (SponsorshipAgreement expired in _sponsors
                .Where(item => item.EndDate < start &&
                    !_sponsors.Any(successor => successor.Id.StartsWith(
                        item.Id + "_renewal_", StringComparison.Ordinal)))
                .ToArray())
            {
                string renewalId = expired.Id + "_renewal_" + start.Year;
                if (_sponsors.Any(item => item.Id == renewalId)) continue;

                long annualValue = Math.Max(12000,
                    (long)Math.Round(expired.AnnualValue * reputationFactor));
                long winBonus = Math.Max(0,
                    (long)Math.Round(expired.WinBonus * reputationFactor));
                long cleanSheetBonus = Math.Max(0,
                    (long)Math.Round(expired.CleanSheetBonus * reputationFactor));
                AddSponsor(new SponsorshipAgreement(renewalId, expired.SponsorName,
                    start, start.AddYears(1).AddDays(-1), annualValue,
                    winBonus, cleanSheetBonus));
                renewed++;
            }
            return renewed;
        }

        /// <summary>Charges monthly stadium operations and performs affordable preventive maintenance.</summary>
        public long ProcessMonthlyStadiumOperations(DateTime date, ClubFinances finances)
        {
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            long totalCost = 0;
            string monthKey = date.ToString("yyyyMM");
            string operationsId = "stadium_operations_" + monthKey;
            if (!finances.Transactions.Any(item => item.Id == operationsId))
            {
                long operatingCost = Stadium.MonthlyOperatingCost;
                if (finances.Balance >= operatingCost)
                {
                    finances.Record(new FinancialTransaction(operationsId, date,
                        FinancialTransactionType.OtherExpense, operatingCost, "Monthly stadium operating costs"));
                    totalCost = checked(totalCost + operatingCost);
                }
            }

            string maintenanceId = "automatic_" + monthKey;
            if (Stadium.Condition <= 80 &&
                !finances.Transactions.Any(item => item.Id == "stadium_maintenance_" + maintenanceId))
            {
                long maintenanceCost = Stadium.MaintenanceCost;
                if (finances.Balance >= maintenanceCost)
                {
                    Stadium.ApplyMaintenance(finances, date, maintenanceId);
                    totalCost = checked(totalCost + maintenanceCost);
                }
            }
            return totalCost;
        }

        public long ProcessMonthlySponsorPayments(DateTime date, ClubFinances finances)
        {
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            long total = 0;
            foreach (SponsorshipAgreement sponsor in _sponsors)
            {
                string transactionId = "sponsor_month_" + sponsor.Id + "_" + date.ToString("yyyyMM");
                if (finances.Transactions.Any(item => item.Id == transactionId))
                {
                    // Recover the paid marker if a save contains the ledger entry but an older
                    // or partially migrated sponsor state.
                    if (sponsor.IsActive(date)) sponsor.MarkMonthlyPayment(date);
                    continue;
                }

                long payment = sponsor.GetMonthlyPayment(date);
                if (payment <= 0) continue;

                // Only mark the instalment as paid after the ledger accepts the income.
                finances.RecordIncome(transactionId, date, FinancialTransactionType.Sponsorship,
                    payment, sponsor.SponsorName + " monthly instalment");
                sponsor.MarkMonthlyPayment(date);
                total = checked(total + payment);
            }
            return total;
        }

        public MatchdayFinancialReport ProcessHomeMatch(string matchId, DateTime date, ClubFinances finances,
            int opponentReputation, double matchImportance, double weatherFactor, int goalsFor, int goalsAgainst)
        {
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match ID is required.", nameof(matchId));
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            if (_processedMatches.Contains(matchId)) throw new InvalidOperationException("This home match has already been processed commercially.");
            int attendance = Supporters.EstimateAttendance(Stadium, Reputation.Value, opponentReputation,
                matchImportance, weatherFactor);
            int premiumCapacity = attendance / 10;
            int familyCapacity = attendance / 5;
            int generalCapacity = attendance - premiumCapacity - familyCapacity;
            long ticketRevenue = (long)generalCapacity * Stadium.GeneralTicketPrice +
                (long)premiumCapacity * Stadium.PremiumTicketPrice +
                (long)familyCapacity * Stadium.FamilyTicketPrice;

            long monthlySponsorIncome = ProcessMonthlySponsorPayments(date, finances);

            long sponsorBonus = 0;
            foreach (SponsorshipAgreement sponsor in _sponsors)
            {
                long bonus = sponsor.MatchBonus(date, goalsFor, goalsAgainst);
                if (bonus > 0)
                {
                    finances.RecordIncome("sponsor_match_" + sponsor.Id + "_" + matchId,
                        date, FinancialTransactionType.Sponsorship, bonus, sponsor.SponsorName + " match bonus");
                    sponsorBonus += bonus;
                }
            }

            finances.RecordIncome("matchday_" + matchId, date, FinancialTransactionType.OtherIncome,
                ticketRevenue, "Home match ticket revenue");
            Supporters.RecordMatch(goalsFor, goalsAgainst, Reputation.Value, opponentReputation, matchImportance);
            Reputation.RecordMatch(goalsFor, goalsAgainst, opponentReputation, matchImportance);
            Stadium.RecordMatchdayWear(attendance);
            var report = new MatchdayFinancialReport(matchId, attendance, ticketRevenue,
                sponsorBonus, monthlySponsorIncome);
            _processedMatches.Add(matchId);
            _reports.Add(report);
            return report;
        }

        internal IReadOnlyCollection<string> ProcessedMatchIds => _processedMatches;

        internal void RestoreMatchdayReport(MatchdayFinancialReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (string.IsNullOrWhiteSpace(report.MatchId) || !_processedMatches.Add(report.MatchId))
                throw new InvalidOperationException("Saved matchday reports contain an invalid or duplicate match ID.");
            _reports.Add(report);
        }

        public bool HasProcessedMatch(string matchId) => _processedMatches.Contains(matchId);
    }
}