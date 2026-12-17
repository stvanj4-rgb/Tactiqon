using System;
using System.Collections.Generic;
using System.Linq;
using Tactiqon.Domain.Clubs;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Interactive manager-facing controller backed by an authoritative minute-by-minute
    /// simulation. Events, score and statistics are produced as the match clock advances.
    /// </summary>
    public sealed class LiveMatchController
    {
        private readonly Club _home;
        private readonly Club _away;
        private readonly MatchLineup _homeLineup;
        private readonly MatchLineup _awayLineup;
        private readonly MatchDaySettings _settings;
        private readonly MatchDaySimulator _simulator;
        private MatchDaySimulator.LiveSession _liveSession;
        private readonly MatchTactics _startingHomeTactics;
        private readonly MatchTactics _startingAwayTactics;
        private readonly List<MatchTacticalChange> _homeChanges = new List<MatchTacticalChange>();
        private readonly List<MatchTacticalChange> _awayChanges = new List<MatchTacticalChange>();
        private readonly List<PlannedSubstitution> _homeSubs = new List<PlannedSubstitution>();
        private readonly List<PlannedSubstitution> _awaySubs = new List<PlannedSubstitution>();
        private readonly List<LiveMatchDecisionData> _decisions = new List<LiveMatchDecisionData>();

        public string HomeClubId => _home.Id;
        public string AwayClubId => _away.Id;
        public MatchLineup HomeLineup => _homeLineup;
        public MatchLineup AwayLineup => _awayLineup;
        public IReadOnlyList<PlannedSubstitution> HomePlannedSubstitutions => _homeSubs.AsReadOnly();
        public IReadOnlyList<PlannedSubstitution> AwayPlannedSubstitutions => _awaySubs.AsReadOnly();
        public int GetPlannedSubstitutionWindowCount(bool homeTeam) =>
            (homeTeam ? _homeSubs : _awaySubs).Select(plan => plan.Minute).Distinct().Count();
        public bool CanQueueSubstitution(bool homeTeam)
        {
            if (State != MatchPlaybackState.Running && State != MatchPlaybackState.Paused &&
                State != MatchPlaybackState.HalfTime) return false;
            List<PlannedSubstitution> plans = homeTeam ? _homeSubs : _awaySubs;
            if (plans.Count >= 5 || CurrentMinute >= 90) return false;
            int nextMinute = CurrentMinute + 1;
            return plans.Any(plan => plan.Minute == nextMinute) ||
                plans.Select(plan => plan.Minute).Distinct().Count() < 3;
        }
        public int GetNextSubstitutionMinute() => NextDecisionMinute();
        public MatchPlaybackState State { get; private set; } = MatchPlaybackState.Ready;
        public int CurrentMinute { get; private set; }
        public int SpeedMultiplier { get; private set; } = 1;
        public MatchTactics HomeTactics { get; private set; }
        public MatchTactics AwayTactics { get; private set; }
        public MatchDayResult Result { get; private set; }
        public int HomeGoals => _liveSession == null ? 0 : _liveSession.HomeGoals;
        public int AwayGoals => _liveSession == null ? 0 : _liveSession.AwayGoals;
        public IReadOnlyList<MatchEvent> LiveEvents => _liveSession == null
            ? Array.Empty<MatchEvent>() : _liveSession.Events;
        public MatchTeamStatistics LiveHomeStatistics => _liveSession == null ? null : _liveSession.HomeStatistics;
        public MatchTeamStatistics LiveAwayStatistics => _liveSession == null ? null : _liveSession.AwayStatistics;
        public IReadOnlyList<MatchPlayerPerformance> GetLivePerformances(bool homeTeam) =>
            _liveSession == null ? Array.Empty<MatchPlayerPerformance>() :
                _liveSession.GetLivePerformances(homeTeam);
        public bool IsComplete => State == MatchPlaybackState.FullTime;
        internal double MinuteProgress => _minuteProgress;
        public MatchLiveStateSnapshot Snapshot => new MatchLiveStateSnapshot(State, CurrentMinute,
            SpeedMultiplier, HomeTactics, AwayTactics, _homeSubs.Count, _awaySubs.Count,
            HomeGoals, AwayGoals, LiveHomeStatistics, LiveAwayStatistics, LiveEvents);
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
            // Revalidate both selected squads at the last possible moment so a
            // stale lineup cannot send an injured, rehabbing or retired player out.
            _homeLineup.ValidateCurrentAvailability();
            _awayLineup.ValidateCurrentAvailability();
            _liveSession = _simulator.BeginLiveSession(_home, _away, _homeLineup, _awayLineup,
                _startingHomeTactics, _startingAwayTactics, _settings);
            foreach (PlannedSubstitution plan in _homeSubs)
                _liveSession.ScheduleSubstitution(true, plan.Minute, plan.PlayerOffId, plan.PlayerOnId);
            foreach (PlannedSubstitution plan in _awaySubs)
                _liveSession.ScheduleSubstitution(false, plan.Minute, plan.PlayerOffId, plan.PlayerOnId);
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
            bool reachedHalfTime = CurrentMinute < 45 && target >= 45;
            int stopMinute = reachedHalfTime ? 45 : target;
            while (_liveSession.CurrentMinute < stopMinute)
                _liveSession.AdvanceOneMinute();
            CurrentMinute = _liveSession.CurrentMinute;
            if (reachedHalfTime)
            {
                _minuteProgress = 45;
                State = MatchPlaybackState.HalfTime;
                return;
            }
            if (CurrentMinute >= 90)
            {
                CurrentMinute = 90;
                Result = _liveSession.Result;
                State = MatchPlaybackState.FullTime;
            }
        }

        public MatchPitchFrame CreatePitchFrame()
        {
            if (_liveSession == null) throw new InvalidOperationException("Start the match before requesting a pitch frame.");
            return MatchPitchProjector.CreateFrame(_homeLineup, _awayLineup, CurrentMinute,
                _liveSession.Events, _liveSession.HomeActivePlayerIds, _liveSession.AwayActivePlayerIds,
                _home.Id, _away.Id, _liveSession.HomeInstructions, _liveSession.AwayInstructions);
        }

        public MatchLivePresentationSnapshot CreatePresentationSnapshot(int momentumWindowMinutes = 15)
        {
            if (_liveSession == null) throw new InvalidOperationException("Start the match before requesting presentation data.");
            var timeline = MatchTimelineBuilder.Build(_liveSession.Events, CurrentMinute);
            return new MatchLivePresentationSnapshot(Snapshot, CreatePitchFrame(),
                GetMomentum(momentumWindowMinutes), timeline);
        }

        public MatchMomentumReport GetMomentum(int windowMinutes = 15)
        {
            if (_liveSession == null) throw new InvalidOperationException("Start the match before requesting momentum.");
            return MatchMomentumAnalyzer.Analyze(Snapshot, _home.Id, _away.Id, windowMinutes);
        }

        public MatchPlayerInstruction GetPlayerInstruction(bool homeTeam, string playerId)
        {
            if (_liveSession == null || string.IsNullOrWhiteSpace(playerId)) return null;
            IReadOnlyList<MatchPlayerInstruction> instructions = homeTeam
                ? _liveSession.HomeInstructions : _liveSession.AwayInstructions;
            return instructions.FirstOrDefault(item => item.PlayerId == playerId);
        }

        public void ChangePlayerInstruction(bool homeTeam, MatchPlayerInstruction instruction)
        {
            EnsureCanMakeDecision();
            if (instruction == null) throw new ArgumentNullException(nameof(instruction));
            _liveSession.ChangePlayerInstruction(homeTeam, instruction);
            _decisions.Add(LiveMatchDecisionData.ForInstruction(CurrentMinute, homeTeam, instruction));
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
            _liveSession.ScheduleTacticalChange(homeTeam, minute, tactics);
            _decisions.Add(LiveMatchDecisionData.ForTactics(CurrentMinute, homeTeam, tactics));
            if (homeTeam) HomeTactics = tactics; else AwayTactics = tactics;
        }

        public void QueueSubstitution(bool homeTeam, string playerOffId, string playerOnId)
        {
            EnsureCanMakeDecision();
            MatchLineup lineup = homeTeam ? _homeLineup : _awayLineup;
            List<PlannedSubstitution> plans = homeTeam ? _homeSubs : _awaySubs;
            if (plans.Count >= 5) throw new InvalidOperationException("Five substitutions have already been scheduled.");
            IReadOnlyList<string> activeIds = homeTeam
                ? _liveSession.HomeActivePlayerIds : _liveSession.AwayActivePlayerIds;
            if (!activeIds.Contains(playerOffId) || !lineup.Bench.Any(player => player.Id == playerOnId) ||
                activeIds.Contains(playerOnId))
                throw new InvalidOperationException("Choose a player currently on the pitch and an unused player from the bench.");
            if (plans.Any(plan => plan.PlayerOffId == playerOffId || plan.PlayerOnId == playerOnId ||
                plan.PlayerOffId == playerOnId))
                throw new InvalidOperationException("A player cannot be substituted off twice or re-enter after being replaced.");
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
            _liveSession.ScheduleSubstitution(homeTeam, minute, playerOffId, playerOnId);
            _decisions.Add(LiveMatchDecisionData.ForSubstitution(CurrentMinute, homeTeam, playerOffId, playerOnId));
        }

        public LiveMatchControllerSaveSnapshot CaptureSaveSnapshot()
        {
            if (_liveSession == null || State == MatchPlaybackState.Ready || State == MatchPlaybackState.FullTime)
                throw new InvalidOperationException("Only an active, started match can be captured as a live-match save.");
            return LiveMatchControllerSaveSnapshot.Capture(this, _home, _away, _homeLineup,
                _awayLineup, _startingHomeTactics, _startingAwayTactics, _settings, _decisions);
        }

        internal void RestoreClockProgress(double minuteProgress)
        {
            if (double.IsNaN(minuteProgress) || double.IsInfinity(minuteProgress) ||
                minuteProgress < CurrentMinute || minuteProgress >= CurrentMinute + 1.000001)
                throw new ArgumentOutOfRangeException(nameof(minuteProgress));
            _minuteProgress = minuteProgress;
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


    }
}