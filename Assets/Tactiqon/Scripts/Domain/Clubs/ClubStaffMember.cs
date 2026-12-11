using System;
namespace Tactiqon.Domain.Clubs
{
    public enum StaffRole { HeadCoach, AssistantCoach, GoalkeepingCoach, FitnessCoach, Physio, Scout, DirectorOfFootball, Analyst }
    public sealed class ClubStaffMember
    {
        public string Id { get; }
        public string Name { get; }
        public StaffRole Role { get; }
        public int Quality { get; }
        public int ExperienceYears { get; }
        public long WeeklyWage { get; }
        public ClubStaffMember(string id, string name, StaffRole role, int quality, int experienceYears, long weeklyWage)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Staff identity is required.");
            if (quality < 1 || quality > 100 || experienceYears < 0 || weeklyWage < 0) throw new ArgumentOutOfRangeException(nameof(quality));
            Id = id; Name = name; Role = role; Quality = quality; ExperienceYears = experienceYears; WeeklyWage = weeklyWage;
        }
    }
}