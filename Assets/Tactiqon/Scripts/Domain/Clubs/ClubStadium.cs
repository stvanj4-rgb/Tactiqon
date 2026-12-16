using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Physical home ground, capacity, condition and maintenance.</summary>
    public sealed class ClubStadium
    {
        public string Name { get; private set; }
        public int Capacity { get; private set; }
        public int Condition { get; private set; }
        public int GeneralTicketPrice { get; private set; }
        public int PremiumTicketPrice { get; private set; }
        public int FamilyTicketPrice { get; private set; }

        public ClubStadium(string name, int capacity = 12000, int condition = 85)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Stadium name is required.", nameof(name));
            if (capacity < 1000 || capacity > 150000) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (condition < 1 || condition > 100) throw new ArgumentOutOfRangeException(nameof(condition));
            Name = name;
            Capacity = capacity;
            Condition = condition;
            SetTicketPrices(18, 35, 12);
        }

        internal void RestoreState(string name, int capacity, int condition,
            int generalTicketPrice, int premiumTicketPrice, int familyTicketPrice)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Stadium name is required.", nameof(name));
            if (capacity < 1000 || capacity > 150000 || condition < 1 || condition > 100)
                throw new ArgumentOutOfRangeException(nameof(capacity));
            Name = name;
            Capacity = capacity;
            Condition = condition;
            SetTicketPrices(generalTicketPrice, premiumTicketPrice, familyTicketPrice);
        }

        public void SetTicketPrices(int general, int premium, int family)
        {
            if (general < 1 || premium < general || family < 1)
                throw new ArgumentOutOfRangeException(nameof(general), "Ticket prices must be positive and premium must be the most expensive.");
            GeneralTicketPrice = general;
            PremiumTicketPrice = premium;
            FamilyTicketPrice = family;
        }

        internal void SetCapacityForWorldGeneration(int capacity)
        {
            if (capacity < 1000 || capacity > 150000) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public long EstimateExpansionCost(int additionalSeats)
        {
            if (additionalSeats < 100 || additionalSeats > 50000) throw new ArgumentOutOfRangeException(nameof(additionalSeats));
            return checked((long)additionalSeats * (Capacity >= 30000 ? 950 : 700));
        }

        public void Expand(int additionalSeats, ClubFinances finances)
        {
            Expand(additionalSeats, finances, DateTime.UtcNow.Date);
        }

        public void Expand(int additionalSeats, ClubFinances finances, DateTime date)
        {
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            long cost = EstimateExpansionCost(additionalSeats);
            if (Capacity + additionalSeats > 150000) throw new InvalidOperationException("Stadium capacity limit reached.");
            string transactionId = "stadium_expansion_" + Name + "_" + Capacity;
            var transaction = new FinancialTransaction(transactionId, date.Date,
                FinancialTransactionType.OtherExpense, cost, "Stadium expansion");
            if (!finances.CanRecord(transaction))
                throw new InvalidOperationException("The club cannot afford this stadium expansion.");
            finances.Record(transaction);
            Capacity += additionalSeats;
        }

        public long MonthlyOperatingCost => Math.Max(1000, (long)Capacity);

        public long MaintenanceCost => Math.Max(1000, (long)Capacity * (101 - Condition) / 180);

        public void ApplyMaintenance(ClubFinances finances, DateTime date, string maintenanceId)
        {
            if (finances == null) throw new ArgumentNullException(nameof(finances));
            if (string.IsNullOrWhiteSpace(maintenanceId)) throw new ArgumentException("Maintenance id is required.", nameof(maintenanceId));
            long cost = MaintenanceCost;
            finances.Record(new FinancialTransaction("stadium_maintenance_" + maintenanceId,
                date, FinancialTransactionType.OtherExpense, cost, "Stadium maintenance"));
            Condition = Math.Min(100, Condition + 18);
        }

        public void RecordMatchdayWear(int attendance)
        {
            if (attendance < 0 || attendance > Capacity) throw new ArgumentOutOfRangeException(nameof(attendance));
            if (attendance > Capacity * 0.8) Condition = Math.Max(1, Condition - 1);
        }
    }
}