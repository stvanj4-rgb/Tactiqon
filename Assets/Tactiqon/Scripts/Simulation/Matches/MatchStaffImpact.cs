using System;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Converts the club's coaching and analysis staff into small, deterministic
    /// matchday preparation bonuses. The result is calculated once per team per match.
    /// </summary>
    public sealed class MatchStaffImpact
    {
        public double AttackBonus { get; }
        public double DefenceBonus { get; }
        public double PassingBonus { get; }

        private MatchStaffImpact(double attackBonus, double defenceBonus, double passingBonus)
        {
            AttackBonus = attackBonus;
            DefenceBonus = defenceBonus;
            PassingBonus = passingBonus;
        }

        public static MatchStaffImpact Evaluate(Club club)
        {
            if (club == null) throw new ArgumentNullException(nameof(club));

            double headCoach = Contribution(club.Staff.Best(StaffRole.HeadCoach));
            double assistant = Contribution(club.Staff.Best(StaffRole.AssistantCoach));
            double analyst = Contribution(club.Staff.Best(StaffRole.Analyst));

            return new MatchStaffImpact(
                Math.Min(2.0, headCoach * 0.65 + assistant * 0.35),
                Math.Min(2.0, headCoach * 0.65 + analyst * 0.35),
                Math.Min(2.0, assistant * 0.45 + analyst * 0.55));
        }

        private static double Contribution(ClubStaffMember member)
        {
            if (member == null) return 0;
            double quality = Math.Max(0, member.Quality - 50) / 25.0;
            double experience = Math.Min(1.0, member.ExperienceYears / 20.0);
            return Math.Min(3.0, quality + experience);
        }
    }
}