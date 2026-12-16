using UnityEngine;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>
    /// Connects the authoritative match controller to the 2D pitch, event cues and camera.
    /// Presentation reacts to simulation facts but never changes match outcomes.
    /// </summary>
    public sealed class MatchPitchPresentationDriver : MonoBehaviour
    {
        [SerializeField] private MatchPitch2DView pitchView;
        [SerializeField] private MatchPitchCameraRig cameraRig;
        [SerializeField] private float playerAnimationSeconds = 0.65f;
        [SerializeField] private float ballAnimationSeconds = 0.35f;
        [SerializeField] private float eventHoldSeconds = 1.1f;
        [SerializeField, Range(0f, 1f)] private float cameraFollowStrength = 0.82f;

        private LiveMatchController _controller;
        private MatchPitchAnimator _animator;
        private MatchEventType? _lastCueEvent;
        private int? _lastCueMinute;
        private bool _presentationVisible;

        public MatchLivePresentationSnapshot LatestSnapshot { get; private set; }

        public void Configure(MatchPitch2DView view, MatchPitchCameraRig rig)
        {
            pitchView = view;
            cameraRig = rig;
        }

        public void Bind(LiveMatchController controller)
        {
            _controller = controller;
            _animator = new MatchPitchAnimator(new MatchPitchAnimationSettings(
                playerAnimationSeconds, ballAnimationSeconds, eventHoldSeconds, cameraFollowStrength));
            _lastCueEvent = null;
            _lastCueMinute = null;
            LatestSnapshot = null;
            RefreshFromController();
        }

        /// <summary>Call after the match controller advances or a manager makes a decision.</summary>
        public void RefreshFromController()
        {
            if (_controller == null || _animator == null) return;

            LatestSnapshot = _controller.CreatePresentationSnapshot();
            MatchPitchFrame target = LatestSnapshot.Pitch;
            _animator.SetTarget(target);

            if (target.HighlightedEvent.HasValue && target.HighlightedEventMinute.HasValue &&
                (target.HighlightedEvent != _lastCueEvent ||
                 target.HighlightedEventMinute != _lastCueMinute))
            {
                _lastCueEvent = target.HighlightedEvent;
                _lastCueMinute = target.HighlightedEventMinute;
                if (cameraRig != null)
                    cameraRig.FocusEvent(target.Ball, target.HighlightedEvent.Value,
                        eventHoldSeconds, cameraFollowStrength);
            }

            if (_presentationVisible && pitchView != null && _animator.Current != null)
                pitchView.Render(_animator.Current);
            if (cameraRig != null)
                cameraRig.SetFollowPoint(target.Ball);
        }

        public void SetCameraMode(MatchPitchCameraMode mode)
        {
            if (cameraRig != null) cameraRig.SetMode(mode);
        }

        public void SetPresentationVisible(bool visible)
        {
            _presentationVisible = visible;
            if (cameraRig != null)
            {
                cameraRig.enabled = visible;
                cameraRig.SetPresentationVisible(visible);
            }
            if (visible && pitchView != null && _animator != null && _animator.Current != null)
                pitchView.Render(_animator.Current);
        }

        private void Update()
        {
            if (!_presentationVisible || _animator == null) return;
            MatchPitchFrame frame = _animator.Advance(Time.deltaTime);
            if (frame == null) return;
            if (pitchView != null) pitchView.Render(frame);
            if (cameraRig != null) cameraRig.SetFollowPoint(frame.Ball);
        }
    }
}