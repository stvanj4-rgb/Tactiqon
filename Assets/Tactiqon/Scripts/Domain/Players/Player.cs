using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactiqon.Domain.Players
{
    /// <summary>Persistent identity and football profile for one player.</summary>
    public sealed class Player
    {
        public string Id { get; }
        public string FullName { get; }
        public int Age { get; private set; }
        public string PrimaryPosition { get; }
        public PlayerAttributes Attributes { get; private set; }
        public PlayerCareerHistory CareerHistory { get; }
        public PlayerDevelopmentProfile DevelopmentProfile { get; }
        public PlayerCondition Condition { get; }
        public PlayerMentalAttributes MentalAttributes { get; private set; }
        public PlayerBehaviorProfile Behavior { get; private set; }
        public PlayerContract Contract { get; private set; }
        private readonly List<PlayerTransferRecord> _transferHistory = new List<PlayerTransferRecord>();
        private readonly List<PlayerDevelopmentRecord> _developmentHistory = new List<PlayerDevelopmentRecord>();
        public IReadOnlyList<PlayerTransferRecord> TransferHistory => _transferHistory.AsReadOnly();
        public IReadOnlyList<PlayerDevelopmentRecord> DevelopmentHistory => _developmentHistory.AsReadOnly();
        public int TransferCount => _transferHistory.Count;
        public long TotalTransferFees => _transferHistory.Sum(item => item.Fee);
        public PlayerCareerStatus CareerStatus { get; private set; }
        public bool IsActive => CareerStatus == PlayerCareerStatus.Active;
        public int OverallRating => PlayerRatingCalculator.GetOverall(this);
        public int PotentialOverallRating => PlayerRatingCalculator.GetEstimatedPotential(this);
        public decimal RecentFormRating => CareerHistory.RecentFormRating;
        public int RecentFormMatchCount => CareerHistory.RecentFormMatchCount;
        public string PlayingStyle => Behavior.PlayingStyle(PrimaryPosition, Attributes);
        public string PersonalityLabel => MentalAttributes.PersonalityLabel;

        public Player(string id, string fullName, int age, string primaryPosition, PlayerAttributes attributes)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Player id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Player name is required.", nameof(fullName));
            if (age < 12 || age > 45) throw new ArgumentOutOfRangeException(nameof(age));
            if (string.IsNullOrWhiteSpace(primaryPosition)) throw new ArgumentException("Position is required.", nameof(primaryPosition));
            Id = id;
            FullName = fullName;
            Age = age;
            PrimaryPosition = primaryPosition;
            Attributes = PlayerAttributes.CreateForPlayer(id, primaryPosition, attributes ?? throw new ArgumentNullException(nameof(attributes)));
            CareerHistory = new PlayerCareerHistory();
            DevelopmentProfile = PlayerDevelopmentProfile.CreateFor(id, Attributes);
            Condition = new PlayerCondition();
            MentalAttributes = PlayerMentalAttributes.CreateFor(id, primaryPosition);
            Behavior = PlayerBehaviorProfile.CreateFor(id, primaryPosition);
            CareerStatus = PlayerCareerStatus.Active;
            int overall = OverallRating;
            Contract = new PlayerContract(new DateTime(2026, 7, 1), new DateTime(2029, 6, 30),
                200 + overall * 30L);
        }

        internal Player(string id, string fullName, int age, string primaryPosition,
            PlayerAttributes attributes, PlayerCareerHistory careerHistory,
            PlayerDevelopmentProfile developmentProfile, PlayerCondition condition,
            PlayerContract contract, IEnumerable<PlayerTransferRecord> transferHistory,
            PlayerCareerStatus careerStatus)
            : this(id, fullName, age, primaryPosition, attributes, careerHistory,
                developmentProfile, condition, PlayerMentalAttributes.CreateFor(id, primaryPosition),
                PlayerBehaviorProfile.CreateFor(id, primaryPosition), contract, transferHistory, careerStatus)
        {
        }

        internal Player(string id, string fullName, int age, string primaryPosition,
            PlayerAttributes attributes, PlayerCareerHistory careerHistory,
            PlayerDevelopmentProfile developmentProfile, PlayerCondition condition,
            PlayerMentalAttributes mentalAttributes, PlayerBehaviorProfile behavior,
            PlayerContract contract, IEnumerable<PlayerTransferRecord> transferHistory,
            PlayerCareerStatus careerStatus)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Player id is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Player name is required.", nameof(fullName));
            if (age < 12 || age > 45) throw new ArgumentOutOfRangeException(nameof(age));
            if (string.IsNullOrWhiteSpace(primaryPosition)) throw new ArgumentException("Position is required.", nameof(primaryPosition));
            Id = id;
            FullName = fullName;
            Age = age;
            PrimaryPosition = primaryPosition;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            CareerHistory = careerHistory ?? throw new ArgumentNullException(nameof(careerHistory));
            DevelopmentProfile = developmentProfile ?? throw new ArgumentNullException(nameof(developmentProfile));
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            MentalAttributes = mentalAttributes ?? throw new ArgumentNullException(nameof(mentalAttributes));
            Behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
            Contract = contract ?? throw new ArgumentNullException(nameof(contract));
            if (careerStatus != PlayerCareerStatus.Active && careerStatus != PlayerCareerStatus.Retired)
                throw new ArgumentOutOfRangeException(nameof(careerStatus));
            CareerStatus = careerStatus;
            if (transferHistory != null)
            {
                foreach (PlayerTransferRecord record in transferHistory)
                {
                    if (record == null) throw new ArgumentException("Transfer history cannot contain null records.", nameof(transferHistory));
                    _transferHistory.Add(record);
                }
            }
        }

        public void TransferContract(DateTime date, DateTime endDate, long weeklyWage)
        {
            Contract.Transfer(date, endDate, weeklyWage);
        }

        internal void RecordSeasonDevelopment(int seasonNumber, int previousAge,
            int previousOverallRating, PlayerTrainingFocus trainingFocus,
            PlayerAttributes previousAttributes, PlayerMentalAttributes previousMentalAttributes)
        {
            if (_developmentHistory.Any(item => item.SeasonNumber == seasonNumber))
                throw new InvalidOperationException("Player development has already been recorded for this season.");
            _developmentHistory.Add(new PlayerDevelopmentRecord(seasonNumber, previousAge, Age,
                previousOverallRating, OverallRating, trainingFocus, previousAttributes, Attributes,
                previousMentalAttributes, MentalAttributes.Clone()));
        }

        internal void RestoreDevelopmentRecord(PlayerDevelopmentRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (_developmentHistory.Any(item => item.SeasonNumber == record.SeasonNumber))
                throw new FormatException("Player development history contains a duplicate season.");
            if (_developmentHistory.Count > 0 && record.SeasonNumber <= _developmentHistory[_developmentHistory.Count - 1].SeasonNumber)
                throw new FormatException("Player development history is not in chronological order.");
            _developmentHistory.Add(record);
        }

        public void RecordTransfer(PlayerTransferRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            _transferHistory.Add(record);
        }

        internal void ApplySeasonDevelopment(PlayerAttributes attributes,
            int trainingQuality, int appearances, decimal averageRating,
            PlayerTrainingFocus trainingFocus, int minutesPlayed = -1)
        {
            if (attributes == null) throw new ArgumentNullException(nameof(attributes));
            if (!IsActive) throw new InvalidOperationException("A retired player cannot develop further.");
            if (Age >= 45) throw new InvalidOperationException("A player cannot age beyond 45.");
            MentalAttributes.Develop(trainingQuality, appearances, averageRating,
                trainingFocus, minutesPlayed);
            Age++;
            Attributes = attributes;
        }

        public void Retire()
        {
            if (!IsActive) return;
            CareerStatus = PlayerCareerStatus.Retired;
        }
    }
}