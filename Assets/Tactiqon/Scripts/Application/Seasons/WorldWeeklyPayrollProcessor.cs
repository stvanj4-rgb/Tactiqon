using System;
using System.Linq;
using Tactiqon.Domain;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Application.Seasons
{
    /// <summary>Settles one weekly payroll across all clubs, without charging a club twice for the same date.</summary>
    public sealed class WorldWeeklyPayrollProcessor
    {
        public WorldWeeklyPayrollReport ProcessWeek(GeneratedFootballWorld world, DateTime paymentDate)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));

            int paid = 0;
            int unpaid = 0;
            long totalPaid = 0;
            foreach (Club club in world.Clubs.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                long playerWages = club.Squads.GetAllPlayers().Sum(player => player.Contract.WeeklyWage);
                long staffWages = club.Staff.WeeklyWages;
                club.Finances.SetPlayerWages(playerWages);
                club.Finances.SetStaffWages(staffWages);

                string payrollKey = "payroll_world_" + club.Id + "_" + paymentDate.ToString("yyyyMMdd");
                if (club.Finances.Transactions.Any(item => item.Id == payrollKey))
                    continue;

                // Arrears have priority over the current payroll. Without this step an
                // unpaid week could remain outstanding forever even after the club
                // later receives enough cash, and new payroll could consume that cash first.
                club.Finances.SettleOutstandingPayrollObligations(paymentDate);
                if (club.Finances.Transactions.Any(item => item.Id == payrollKey))
                    continue;

                long amount = checked(playerWages + staffWages);
                bool hasOverdueArrears = club.Finances.OutstandingPayrollObligations
                    .Any(item => item.DueDate <= paymentDate.Date);
                if (hasOverdueArrears || amount > club.Finances.Balance)
                {
                    // Preserve deterministic, once-only payroll obligations while
                    // preventing newer wages from leapfrogging older unpaid weeks.
                    club.Finances.RecordUnpaidPayroll(payrollKey, paymentDate, amount);
                    unpaid++;
                    continue;
                }

                club.Finances.ProcessWeeklyWages(paymentDate, "world_" + club.Id + "_" +
                    paymentDate.ToString("yyyyMMdd"));
                paid++;
                totalPaid = checked(totalPaid + amount);
            }

            return new WorldWeeklyPayrollReport(paymentDate.Date, paid, unpaid, totalPaid);
        }
    }

    public sealed class WorldWeeklyPayrollReport
    {
        public DateTime PaymentDate { get; }
        public int ClubsPaid { get; }
        public int ClubsUnpaid { get; }
        public long TotalPaid { get; }

        public WorldWeeklyPayrollReport(DateTime paymentDate, int clubsPaid, int clubsUnpaid, long totalPaid)
        {
            PaymentDate = paymentDate.Date;
            ClubsPaid = clubsPaid;
            ClubsUnpaid = clubsUnpaid;
            TotalPaid = totalPaid;
        }
    }
}
