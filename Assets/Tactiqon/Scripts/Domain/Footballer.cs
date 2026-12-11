using System;

namespace Tactiqon.Domain
{
    public enum PlayerPosition { Goalkeeper, CentreBack, FullBack, DefensiveMidfielder, CentralMidfielder, AttackingMidfielder, Winger, Striker }

    [Serializable]
    public sealed class Footballer
    {
        public string Id;
        public string FullName;
        public int Age;
        public PlayerPosition PrimaryPosition;
        public int Overall;
        public int PotentialEstimate;
        public int Fitness = 100;
        public int Morale = 70;
        public int ContractYears;
        public long WeeklyWage;

        public Footballer(string id, string fullName, int age, PlayerPosition position, int overall, int potentialEstimate)
        {
            Id = id;
            FullName = fullName;
            Age = Math.Max(12, Math.Min(45, age));
            PrimaryPosition = position;
            Overall = Math.Max(1, Math.Min(100, overall));
            PotentialEstimate = Math.Max(1, Math.Min(100, potentialEstimate));
        }
    }
}