using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Interactive manager-facing match controller. Manager decisions are scheduled at
    /// future match minutes and are applied by the authoritative deterministic simulator
    /// when the presentation clock reaches full-time.
    /// </summary>
    public sealed class LiveMatchController
    {
        private readonly Club _home;
        private readonly Club _away;
        private readonly MatchLineup _homeLineup;
        private readonly MatchLineup _awayLineup;
        private readonly MatchDaySettings _settings;
        private readonly MatchDaySimulator _simulator;
        private readonly MatchTactics _startingHomeTactics;
        private readonly MatchTactics _startingAwayTactics;
        private readonly List<MatchTacticalChange> _homeChanges = new List<MatchTacticalChange>();
        private readonly List<MatchTacticalChange> _awayChanges = new List<MatchTacticalChange>();
        private readonly List<PlannedSubstitution> _homeSubs = new List<PlannedSubstitution>();
        private readonly List<PlannedSubstitution> _awaySubs = new List<PlannedSubstitution>();

        public MatchPlaybackState State { get; private set; } = MatchPlaybackState.Ready;
        public int CurrentMinute { get; private set; }
        public int SpeedMultiplier { get; private set; } = 1;
        public MatchTactics HomeTactics { get; private set; }
        public MatchTactics AwayTactics { get; private set; }
        public MatchDayResult Result { get; private set; }
        public bool IsManagedHome => true;
        public bool IsComplete => State == MatchPlaybackState.FullTime;
        public MatchLiveStateSnapshot Snapshot => new MatchLiveStateSnapshot(State, CurrentMinute,
            SpeedMultiplier, HomeTactics, AwayTactics, _homeSubs.Count, _awaySubs.Count);
        private double _minuteProgress;

        public LiveMatchController(Club home, Club away, MatchLineup homeLineup,
            MatchLineup awayLineup, MatchTactics homeTactics, MatchTactics awayTactics,
            MatchDaySettings settings, MatchDaySimulator simulator = null)
        {
            _home = home ?? throw new ArgumentNullException(nameof(home));
            _away = away ?? throw new ArgumentNullException(nameof(away));
            _homeLineup = homeLineup ?? throw new ArgumentNullException(nameof(homeLineup));
            _awayLineup = awayLineup ?? throw new ArgumentNullException(nameof(awayLineup));
            _startingHomeTactics = homeTactics ?? throw new ArgumentNullException(nameof(homeTactics));
            _startingAwayTactics = awayTactics ?? throw new ArgumentNullException(nameof(awayTactics));
            HomeTactics = _startingHomeTactics;
            AwayTactics = _startingAwayTactics;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _simulator = simulator ?? new MatchDaySimulator();
            if (_home.Id == _away.Id) throw new ArgumentException("A club cannot play against itself.");
            CopyExistingPlans(_homeLineup, _homeSubs);
            CopyExistingPlans(_awayLineup, _awaySubs);
        }

        public void Start()
        {
            if (State != MatchPlaybackState.Ready) throw new InvalidOperationException("Match can only be started once.");
            State = MatchPlaybackState.Running;
        }

        public void SetSpeed(int multiplier)
        {
            if (multiplier < 1 || multiplier > 3) throw new ArgumentOutOfRangeException(nameof(multiplier));
            EnsureNotComplete();
            SpeedMultiplier = multiplier;
        }

        public void Pause()
        {
            if (State != MatchPlaybackState.Running) throw new InvalidOperationException("Only a running match can be paused.");
            State = MatchPlaybackState.Paused;
        }

        public void Resume()
        {
            if (State != MatchPlaybackState.Paused) throw new InvalidOperationException("Only a manually paused match can resume.");
            State = MatchPlaybackState.Running;
        }

        public void ContinueAfterHalfTime()
        {
            if (State != MatchPlaybackState.HalfTime) throw new InvalidOperationException("The match is not at half-time.");
            State = MatchPlaybackState.Running;
        }

        public void AdvanceFrame(double realSeconds)
        {
            if (double.IsNaN(realSeconds) || double.IsInfinity(realSeconds) || realSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(realSeconds));
            if (State != MatchPlaybackState.Running || realSeconds == 0) return;
            _minuteProgress += realSeconds * SpeedMultiplier * 0.5;
            int target = Math.Min(90, (int)Math.Floor(_minuteProgress + 0.0000001));
            if (CurrentMinute < 45 && target >= 45)
            {
                CurrentMinute = 45;
                _minuteProgress = 45;
                State = MatchPlaybackState.HalfTime;
                return;
            }
            CurrentMinute = target;
            if (CurrentMinute >= 90)
            {
                CurrentMinute = 90;
                Result = _simulator.Simulate(_home, _away,
                    BuildLineup(_home, _homeLineup, _homeSubs),
                    BuildLineup(_away, _awayLineup, _awaySubs),
                    _startingHomeTactics, _startingAwayTactics, _settings,
                    _homeChanges.OrderBy(change => change.Minute).ToList(),
                    _awayChanges.OrderBy(change => change.Minute).ToList());
                State = MatchPlaybackState.FullTime;
            }
        }

        public void ChangeTactics(bool homeTeam, MatchTactics tactics)
        {
            EnsureCanMakeDecision();
            if (tactics == null) throw new ArgumentNullException(nameof(tactics));
            int minute = NextDecisionMinute();
            List<MatchTacticalChange> changes = homeTeam ? _homeChanges : _awayChanges;
            if (changes.Any(change => change.Minute == minute))
                throw new InvalidOperationException("A tactical change is already scheduled for the next match minute.");
            changes.Add(new MatchTacticalChange(minute, tactics));
            if (homeTeam) HomeTactics = tactics; else AwayTactics = tactics;
        }

        public void QueueSubstitution(bool homeTeam, string playerOffId, string playerOnId)
        {
            EnsureCanMakeDecision();
            MatchLineup lineup = homeTeam ? _homeLineup : _awayLineup;
            List<PlannedSubstitution> plans = homeTeam ? _homeSubs : _awaySubs;
            if (plans.Count >= 5) throw new InvalidOperationException("Five substitutions have already been scheduled.");
            if (!lineup.StartingEleven.Any(player => player.Id == playerOffId) ||
                !lineup.Bench.Any(player => player.Id == playerOnId))
                throw new InvalidOperationException("Choose a starter to replace and an eligible player from the bench.");
            if (plans.Any(plan => plan.PlayerOffId == playerOffId || plan.PlayerOnId == playerOnId))
                throw new InvalidOperationException("A player cannot be involved in more than one planned substitution.");
            int minute = NextDecisionMinute();
            if (plans.Any(plan => plan.Minute == minute))
            {
                if (plans.Count(plan => plan.Minute == minute) >= 5)
                    throw new InvalidOperationException("Too many substitutions in this stoppage.");
            }
            var proposed = new PlannedSubstitution(minute, playerOffId, playerOnId);
            if (plans.Select(plan => plan.Minute).Append(minute).Distinct().Count() > 3)
                throw new InvalidOperationException("Substitutions may use no more than three stoppage windows.");
            plans.Add(proposed);
        }

        private int NextDecisionMinute()
        {
            if (CurrentMinute >= 90) throw new InvalidOperationException("The match is complete.");
            return Math.Min(90, CurrentMinute + 1);
        }

        private void EnsureCanMakeDecision()
        {
            if (State != MatchPlaybackState.Running && State != MatchPlaybackState.Paused &&
                State != MatchPlaybackState.HalfTime)
                throw new InvalidOperationException("Start the match before making manager decisions.");
            EnsureNotComplete();
        }

        private void EnsureNotComplete()
        {
            if (State == MatchPlaybackState.FullTime) throw new InvalidOperationException("The match is complete.");
        }

        private static void CopyExistingPlans(MatchLineup lineup, List<PlannedSubstitution> target)
        {
            target.AddRange(lineup.PlannedSubstitutions);
        }

        private static MatchLineup BuildLineup(Club club, MatchLineup original, List<PlannedSubstitution> plans)
        {
            return new MatchLineup(club, original.Team,
                original.StartingEleven.Select(player => player.Id),
                original.Bench.Select(player => player.Id),
                plans.OrderBy(plan => plan.Minute).ToList(),
                original.Formation, original.Instructions);
        }
    }
}