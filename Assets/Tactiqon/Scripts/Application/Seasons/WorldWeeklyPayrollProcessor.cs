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

                if (club.Finances.OutstandingPayrollObligations.Any(item => item.Id == payrollKey))
                {
                    unpaid++;
                    continue;
                }

                long amount = checked(playerWages + staffWages);
                if (amount > club.Finances.Balance)
                {
                    // The obligation and the paid transaction deliberately share the same
                    // deterministic payroll key, so a date can never be charged twice.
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
