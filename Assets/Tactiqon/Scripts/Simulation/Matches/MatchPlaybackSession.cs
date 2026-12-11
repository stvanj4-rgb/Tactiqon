using System;
using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    public enum MatchPlaybackState { Ready, Running, HalfTime, Paused, FullTime }

    /// <summary>Plays back a completed match timeline; presentation never changes the match result.</summary>
    public sealed class MatchPlaybackSession
    {
        private readonly MatchDayResult _result;
        private readonly List<MatchEvent> _visibleEvents = new List<MatchEvent>();
        private int _eventCursor;
        private double _minuteProgress;

        public MatchPlaybackState State { get; private set; }
        public int CurrentMinute { get; private set; }
        public int HomeGoals { get; private set; }
        public int AwayGoals { get; private set; }
        public int SpeedMultiplier { get; private set; } = 1;
        public IReadOnlyList<MatchEvent> VisibleEvents => _visibleEvents.AsReadOnly();
        public MatchDayResult FinalResult => State == MatchPlaybackState.FullTime ? _result : null;
        public bool IsPaused => State == MatchPlaybackState.Paused || State == MatchPlaybackState.HalfTime;
        public bool IsComplete => State == MatchPlaybackState.FullTime;

        public MatchPlaybackSession(MatchDayResult result)
        {
            _result = result ?? throw new ArgumentNullException(nameof(result));
            State = MatchPlaybackState.Ready;
        }

        public void Start()
        {
            if (State != MatchPlaybackState.Ready) throw new InvalidOperationException("Playback can only be started once.");
            State = MatchPlaybackState.Running;
            RevealEventsAtCurrentMinute();
        }

        public void SetSpeed(int multiplier)
        {
            if (multiplier < 1 || multiplier > 3) throw new ArgumentOutOfRangeException(nameof(multiplier), "Speed must be 1x, 2x or 3x.");
            if (State == MatchPlaybackState.FullTime) throw new InvalidOperationException("A completed match cannot change speed.");
            SpeedMultiplier = multiplier;
        }

        public void Pause()
        {
            if (State != MatchPlaybackState.Running) throw new InvalidOperationException("Only a running match can be paused.");
            State = MatchPlaybackState.Paused;
        }

        public void Resume()
        {
            if (State != MatchPlaybackState.Paused) throw new InvalidOperationException("Only a manually paused match can be resumed.");
            State = MatchPlaybackState.Running;
        }

        public void ContinueAfterHalfTime()
        {
            if (State != MatchPlaybackState.HalfTime) throw new InvalidOperationException("The match is not at half-time.");
            State = MatchPlaybackState.Running;
        }

        /// <summary>At 1x each half lasts 90 seconds; at 2x 45 seconds; at 3x 30 seconds.</summary>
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
                RevealEventsAtCurrentMinute();
                State = MatchPlaybackState.HalfTime;
                return;
            }
            CurrentMinute = target;
            RevealEventsAtCurrentMinute();
            if (CurrentMinute >= 90)
            {
                CurrentMinute = 90;
                State = MatchPlaybackState.FullTime;
            }
        }

        private void RevealEventsAtCurrentMinute()
        {
            while (_eventCursor < _result.Events.Count && _result.Events[_eventCursor].Minute <= CurrentMinute)
            {
                MatchEvent item = _result.Events[_eventCursor++];
                _visibleEvents.Add(item);
                if (item.Type == MatchEventType.Goal)
                {
                    if (item.TeamId == _result.HomeClubId) HomeGoals++;
                    else if (item.TeamId == _result.AwayClubId) AwayGoals++;
                }
            }
        }
    }
}