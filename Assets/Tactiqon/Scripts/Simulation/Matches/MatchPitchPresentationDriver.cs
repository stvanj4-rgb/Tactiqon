using UnityEngine;
namespace Tactiqon.Simulation.Matches
{
    /// <summary>Connects the authoritative match controller to the 2D pitch and camera presentation.</summary>
    public sealed class MatchPitchPresentationDriver : MonoBehaviour
    {
        [SerializeField] private MatchPitch2DView pitchView;
        [SerializeField] private MatchPitchCameraRig cameraRig;
        [SerializeField] private float playerAnimationSeconds=0.65f;
        [SerializeField] private float ballAnimationSeconds=0.35f;
        private LiveMatchController _controller;
        private MatchPitchAnimator _animator;
        public MatchLivePresentationSnapshot LatestSnapshot { get; private set; }

        public void Configure(MatchPitch2DView view, MatchPitchCameraRig rig)
        {
            pitchView = view;
            cameraRig = rig;
        }

        public void Bind(LiveMatchController controller)
        {
            _controller=controller;
            _animator=new MatchPitchAnimator(new MatchPitchAnimationSettings(playerAnimationSeconds,ballAnimationSeconds));
            RefreshFromController();
        }
        /// <summary>Call after the match controller advances or a manager makes a decision.</summary>
        public void RefreshFromController()
        {
            if(_controller==null)return;
            LatestSnapshot=_controller.CreatePresentationSnapshot();
            _animator.SetTarget(LatestSnapshot.Pitch);
            if(pitchView!=null && _animator.Current!=null)pitchView.Render(_animator.Current);
            if(cameraRig!=null)cameraRig.SetFollowPoint(LatestSnapshot.Pitch.Ball);
        }
        public void SetCameraMode(MatchPitchCameraMode mode)
        { if(cameraRig!=null)cameraRig.SetMode(mode); }
        public void SetPresentationVisible(bool visible)
        { if(cameraRig!=null)cameraRig.SetPresentationVisible(visible); }
        private void Update()
        {
            if(_animator==null)return;
            var frame=_animator.Advance(Time.deltaTime);
            if(frame!=null && pitchView!=null)pitchView.Render(frame);
            if(frame!=null && cameraRig!=null)cameraRig.SetFollowPoint(frame.Ball);
        }
    }
}