using System;
using UnityEngine;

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
        [Range(1, 100)] public int Overall;
        [Range(1, 100)] public int PotentialEstimate;
        [Range(1, 100)] public int Fitness = 100;
        [Range(1, 100)] public int Morale = 70;
        public int ContractYears;
        public long WeeklyWage;

        public Footballer(string id, string fullName, int age, PlayerPosition position, int overall, int potentialEstimate)
        {
            Id = id;
            FullName = fullName;
            Age = Mathf.Clamp(age, 12, 45);
            PrimaryPosition = position;
            Overall = Mathf.Clamp(overall, 1, 100);
            PotentialEstimate = Mathf.Clamp(potentialEstimate, 1, 100);
        }
    }
}