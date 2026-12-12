using System;
using System.Collections.Generic;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Smoothly follows changing simulation frames without restarting the transition
    /// whenever the presentation driver supplies a newer target.
    /// </summary>
    public sealed class MatchPitchAnimator
    {
        private MatchPitchFrame _target;
        private readonly MatchPitchAnimationSettings _settings;

        public MatchPitchFrame Current { get; private set; }

        public MatchPitchAnimator(MatchPitchAnimationSettings settings = null)
        {
            _settings = settings ?? new MatchPitchAnimationSettings();
        }

        public void SetTarget(MatchPitchFrame frame)
        {
            if (frame == null) return;

            _target = frame;
            if (Current == null)
                Current = frame;
        }

        public MatchPitchFrame Advance(float deltaSeconds)
        {
            if (_target == null) return Current;

            float delta = deltaSeconds < 0f ? 0f : deltaSeconds;
            float playerBlend = GetBlend(delta, _settings.PlayerTransitionSeconds);
            float ballBlend = GetBlend(delta, _settings.BallTransitionSeconds);

            var currentById = new Dictionary<string, MatchPitchPlayerState>();
            if (Current != null)
            {
                foreach (MatchPitchPlayerState player in Current.Players)
                    currentById[player.PlayerId] = player;
            }

            var players = new List<MatchPitchPlayerState>(_target.Players.Count);
            foreach (MatchPitchPlayerState targetPlayer in _target.Players)
            {
                MatchPitchPlayerState currentPlayer;
                MatchPitchPoint position = currentById.TryGetValue(targetPlayer.PlayerId, out currentPlayer)
                    ? MatchPitchPoint.Lerp(currentPlayer.Position, targetPlayer.Position, playerBlend)
                    : targetPlayer.Position;

                players.Add(new MatchPitchPlayerState(
                    targetPlayer.PlayerId,
                    targetPlayer.PlayerName,
                    targetPlayer.IsHome,
                    targetPlayer.IsOnPitch,
                    position,
                    targetPlayer.Role,
                    targetPlayer.Focus));
            }

            MatchPitchPoint currentBall = Current == null ? _target.Ball : Current.Ball;
            MatchPitchPoint ball = MatchPitchPoint.Lerp(currentBall, _target.Ball, ballBlend);

            Current = new MatchPitchFrame(
                _target.Minute,
                ball,
                players,
                _target.HighlightedPlayerId,
                _target.HighlightedEvent);

            return Current;
        }

        private static float GetBlend(float deltaSeconds, float transitionSeconds)
        {
            if (deltaSeconds <= 0f) return 0f;
            if (transitionSeconds <= 0f) return 1f;

            // Reach roughly 98% of a stationary target within the configured duration.
            return 1f - (float)Math.Exp(-4f * deltaSeconds / transitionSeconds);
        }
    }
}
