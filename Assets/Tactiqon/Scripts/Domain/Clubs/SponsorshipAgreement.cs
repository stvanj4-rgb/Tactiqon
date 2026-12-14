using System;

namespace Tactiqon.Domain.Clubs
{
    /// <summary>Time-limited sponsor contract with monthly instalments and result bonuses.</summary>
    public sealed class SponsorshipAgreement
    {
        private int _lastPaidYear;
        private int _lastPaidMonth;
        public string Id { get; }
        public string SponsorName { get; }
        public DateTime StartDate { get; }
        public DateTime EndDate { get; }
        public long AnnualValue { get; }
        public long WinBonus { get; }
        public long CleanSheetBonus { get; }
        internal int LastPaidYear => _lastPaidYear;
        internal int LastPaidMonth => _lastPaidMonth;

        public SponsorshipAgreement(string id, string sponsorName, DateTime startDate, DateTime endDate,
            long annualValue, long winBonus = 0, long cleanSheetBonus = 0)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(sponsorName))
                throw new ArgumentException("Sponsor identity is required.");
            if (endDate.Date < startDate.Date) throw new ArgumentException("Sponsor contract end date must follow its start date.");
            if (annualValue < 0 || winBonus < 0 || cleanSheetBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(annualValue));
            Id = id;
            SponsorName = sponsorName;
            StartDate = startDate.Date;
            EndDate = endDate.Date;
            AnnualValue = annualValue;
            WinBonus = winBonus;
            CleanSheetBonus = cleanSheetBonus;
        }

        internal void RestorePaymentState(int year, int month)
        {
            if (year < 0 || year > 9999 || month < 0 || month > 12 ||
                (year == 0) != (month == 0))
                throw new ArgumentOutOfRangeException(nameof(year));
            _lastPaidYear = year;
            _lastPaidMonth = month;
        }

        public bool IsActive(DateTime date) => date.Date >= StartDate && date.Date <= EndDate;

        /// <summary>
        /// Returns the scheduled instalment for a calendar month, distributing any
        /// annual-value remainder across the first months of each contract year.
        /// This guarantees that twelve consecutive active monthly instalments add
        /// up to the exact annual contract value.
        /// </summary>
        internal long GetScheduledMonthlyPayment(DateTime date)
        {
            if (!IsActive(date)) return 0;
            int monthsSinceStart = (date.Year - StartDate.Year) * 12 + date.Month - StartDate.Month;
            int monthInContractYear = monthsSinceStart % 12;
            long instalment = AnnualValue / 12;
            if (monthInContractYear < AnnualValue % 12) instalment++;
            return instalment;
        }

        public long GetMonthlyPayment(DateTime date)
        {
            if (_lastPaidYear == date.Year && _lastPaidMonth == date.Month) return 0;
            return GetScheduledMonthlyPayment(date);
        }

        internal void MarkMonthlyPayment(DateTime date)
        {
            if (!IsActive(date)) throw new InvalidOperationException("An inactive sponsorship cannot be marked as paid.");
            _lastPaidYear = date.Year;
            _lastPaidMonth = date.Month;
        }

        public long MonthlyPayment(DateTime date)
        {
            long payment = GetMonthlyPayment(date);
            if (payment > 0) MarkMonthlyPayment(date);
            return payment;
        }

        public long MatchBonus(DateTime date, int goalsFor, int goalsAgainst)
        {
            if (!IsActive(date)) return 0;
            long bonus = goalsFor > goalsAgainst ? WinBonus : 0;
            if (goalsAgainst == 0) bonus = checked(bonus + CleanSheetBonus);
            return bonus;
        }
    }
}