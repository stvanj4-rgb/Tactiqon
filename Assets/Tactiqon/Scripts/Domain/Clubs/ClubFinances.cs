using System;
using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Domain.Clubs
{
    public sealed class ClubFinances
    {
        private readonly List<FinancialTransaction> _transactions = new List<FinancialTransaction>();
        private readonly HashSet<string> _transactionIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<OutstandingPayrollObligation> _outstandingPayrollObligations =
            new List<OutstandingPayrollObligation>();
        public long Balance { get; private set; }
        public long TransferBudget { get; private set; }
        public long WeeklyWageBudget { get; private set; }
        public long WeeklyPlayerWages { get; private set; }
        public long WeeklyStaffWages { get; private set; }
        public long WeeklyWageTotal => checked(WeeklyPlayerWages + WeeklyStaffWages);
        public long RemainingWeeklyWageBudget => WeeklyWageBudget - WeeklyWageTotal;
        public IReadOnlyList<FinancialTransaction> Transactions => _transactions.AsReadOnly();
        public IReadOnlyList<OutstandingPayrollObligation> OutstandingPayrollObligations =>
            _outstandingPayrollObligations.AsReadOnly();
        public long TotalIncome => SumTransactions(IsIncome);
        public long TotalExpenses => SumTransactions(transaction => !IsIncome(transaction));
        public long NetResult => checked(TotalIncome - TotalExpenses);

        public ClubFinancialSummary GetSummary(DateTime fromInclusive, DateTime toExclusive)
        {
            DateTime start = fromInclusive.Date;
            DateTime end = toExclusive.Date;
            if (end <= start) throw new ArgumentException("Summary end date must follow its start date.", nameof(toExclusive));

            long income = 0;
            long expenses = 0;
            int incomeCount = 0;
            int expenseCount = 0;
            foreach (FinancialTransaction transaction in _transactions)
            {
                if (transaction.Date < start || transaction.Date >= end) continue;
                if (IsIncome(transaction))
                {
                    income = checked(income + transaction.Amount);
                    incomeCount++;
                }
                else
                {
                    expenses = checked(expenses + transaction.Amount);
                    expenseCount++;
                }
            }
            return new ClubFinancialSummary(start, end, income, expenses, incomeCount, expenseCount);
        }

        private long SumTransactions(Func<FinancialTransaction, bool> predicate)
        {
            long total = 0;
            foreach (FinancialTransaction transaction in _transactions)
                if (predicate(transaction)) total = checked(total + transaction.Amount);
            return total;
        }

        private static bool IsIncome(FinancialTransaction transaction) =>
            transaction.Type == FinancialTransactionType.TransferIncome ||
            transaction.Type == FinancialTransactionType.Sponsorship ||
            transaction.Type == FinancialTransactionType.PrizeMoney ||
            transaction.Type == FinancialTransactionType.OtherIncome;

        public ClubFinances(long balance = 5000000, long transferBudget = 1000000, long weeklyWageBudget = 100000)
        {
            if (balance < 0 || transferBudget < 0 || weeklyWageBudget < 0) throw new ArgumentOutOfRangeException(nameof(balance));
            Balance = balance; TransferBudget = transferBudget; WeeklyWageBudget = weeklyWageBudget;
        }

        internal ClubFinances(long balance, long transferBudget, long weeklyWageBudget,
            long weeklyPlayerWages, long weeklyStaffWages,
            IEnumerable<FinancialTransaction> transactions,
            IEnumerable<OutstandingPayrollObligation> outstandingPayrollObligations = null)
            : this(balance, transferBudget, weeklyWageBudget)
        {
            if (weeklyPlayerWages < 0 || weeklyStaffWages < 0)
                throw new ArgumentOutOfRangeException(nameof(weeklyPlayerWages));
            WeeklyPlayerWages = weeklyPlayerWages;
            WeeklyStaffWages = weeklyStaffWages;
            if (transactions == null) throw new ArgumentNullException(nameof(transactions));
            foreach (FinancialTransaction transaction in transactions)
            {
                if (transaction == null) throw new ArgumentException("Saved transactions cannot contain null entries.", nameof(transactions));
                if (!_transactionIds.Add(transaction.Id))
                    throw new InvalidOperationException("Saved financial transactions contain duplicate IDs.");
                _transactions.Add(transaction);
            }
            if (outstandingPayrollObligations != null)
            {
                var obligationIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (OutstandingPayrollObligation obligation in outstandingPayrollObligations)
                {
                    if (obligation == null)
                        throw new ArgumentException("Saved payroll obligations cannot contain null entries.", nameof(outstandingPayrollObligations));
                    if (!obligationIds.Add(obligation.Id))
                        throw new InvalidOperationException("Saved payroll obligations contain duplicate IDs.");
                    if (_transactionIds.Contains(obligation.Id))
                        throw new InvalidOperationException("A payroll obligation cannot also be recorded as paid.");
                    _outstandingPayrollObligations.Add(obligation);
                }
            }
        }
        public bool CanAffordTransfer(long fee) => fee >= 0 && fee <= TransferBudget && fee <= Balance;
        public bool CanAffordWeeklyWage(long wage) => wage >= 0 && WeeklyWageTotal <= WeeklyWageBudget &&
            wage <= WeeklyWageBudget - WeeklyWageTotal;
        public void SetPlayerWages(long total)
        {
            if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
            checked { _ = total + WeeklyStaffWages; }
            WeeklyPlayerWages = total;
        }
        public void SetStaffWages(long total)
        {
            if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
            checked { _ = WeeklyPlayerWages + total; }
            WeeklyStaffWages = total;
        }
        public void SetWeeklyWageBudget(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            WeeklyWageBudget = amount;
        }
        /// <summary>
        /// Checks whether a transaction can be committed without changing this ledger.
        /// Used to preflight both sides of a transfer before either club is charged.
        /// </summary>
        public bool CanRecord(FinancialTransaction transaction)
        {
            if (transaction == null) return false;
            if (_transactionIds.Contains(transaction.Id)) return false;
            bool income = IsIncome(transaction);
            if (!income && transaction.Amount > Balance) return false;
            try
            {
                checked
                {
                    _ = income ? Balance + transaction.Amount : Balance - transaction.Amount;
                    if (transaction.Type == FinancialTransactionType.TransferIncome)
                        _ = TransferBudget + transaction.Amount;
                }
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        public void Record(FinancialTransaction transaction)
        {
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            if (_transactionIds.Contains(transaction.Id))
                throw new InvalidOperationException("Duplicate financial transaction.");

            bool income = IsIncome(transaction);
            if (!income && transaction.Amount > Balance)
                throw new InvalidOperationException("Insufficient club balance.");

            // Calculate every affected value before mutating state. A rejected or overflowing
            // transaction must not reserve its ID or partially alter the club's finances.
            long nextBalance = income
                ? checked(Balance + transaction.Amount)
                : checked(Balance - transaction.Amount);
            long nextTransferBudget = TransferBudget;
            if (transaction.Type == FinancialTransactionType.TransferExpense)
                nextTransferBudget = Math.Max(0, TransferBudget - transaction.Amount);
            else if (transaction.Type == FinancialTransactionType.TransferIncome)
                nextTransferBudget = checked(TransferBudget + transaction.Amount);

            _transactionIds.Add(transaction.Id);
            Balance = nextBalance;
            TransferBudget = nextTransferBudget;
            _transactions.Add(transaction);
        }
        public bool RecordUnpaidPayroll(string id, DateTime dueDate, long amount)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Payroll obligation ID is required.", nameof(id));
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (_transactionIds.Contains(id) ||
                _outstandingPayrollObligations.Any(item => item.Id == id))
                return false;
            _outstandingPayrollObligations.Add(new OutstandingPayrollObligation(id, dueDate, amount));
            return true;
        }

        /// <summary>
        /// Pays due payroll arrears in due-date order whenever the club can afford
        /// the full outstanding amount. The original obligation ID becomes the
        /// transaction ID, preventing the same arrears from being paid twice.
        /// </summary>
        public int SettleOutstandingPayrollObligations(DateTime paymentDate)
        {
            DateTime date = paymentDate.Date;
            int settled = 0;
            foreach (OutstandingPayrollObligation obligation in _outstandingPayrollObligations
                .Where(item => item.DueDate <= date)
                .OrderBy(item => item.DueDate)
                .ThenBy(item => item.Id, StringComparer.Ordinal)
                .ToArray())
            {
                if (obligation.Amount > Balance) continue;
                Record(new FinancialTransaction(obligation.Id, date,
                    FinancialTransactionType.WagePayment, obligation.Amount,
                    "Settlement of overdue weekly payroll"));
                _outstandingPayrollObligations.Remove(obligation);
                settled++;
            }
            return settled;
        }

        public void ProcessWeeklyWages(DateTime date, string payrollId)
        {
            if (string.IsNullOrWhiteSpace(payrollId)) throw new ArgumentException("Payroll id is required.", nameof(payrollId));
            long total = WeeklyWageTotal;
            Record(new FinancialTransaction("payroll_" + payrollId, date,
                FinancialTransactionType.WagePayment, total, "Weekly player and staff payroll"));
        }
        public void RecordIncome(string id, DateTime date, FinancialTransactionType type, long amount, string description)
        {
            if (type != FinancialTransactionType.Sponsorship && type != FinancialTransactionType.PrizeMoney &&
                type != FinancialTransactionType.OtherIncome) throw new ArgumentException("Transaction type is not an income type.", nameof(type));
            Record(new FinancialTransaction(id, date, type, amount, description));
        }
        public void AddTransferBudget(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            TransferBudget = checked(TransferBudget + amount);
        }
    }
}