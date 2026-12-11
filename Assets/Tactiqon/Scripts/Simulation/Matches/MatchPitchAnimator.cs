using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    /// <summary>Frame interpolation helper suitable for Update/LateUpdate in a Unity view.</summary>
    public sealed class MatchPitchAnimator
    {
        private MatchPitchFrame _from;
        private MatchPitchFrame _to;
        private float _elapsed;
        private readonly MatchPitchAnimationSettings _settings;
        public MatchPitchFrame Current { get; private set; }
        public MatchPitchAnimator(MatchPitchAnimationSettings settings=null)
        { _settings=settings??new MatchPitchAnimationSettings(); }
        public void SetTarget(MatchPitchFrame frame)
        {
            if(frame==null)return;
            _from=Current??frame; _to=frame; _elapsed=0f;
            if(Current==null)Current=frame;
        }
        public MatchPitchFrame Advance(float deltaSeconds)
        {
            if(_to==null)return Current;
            _elapsed += deltaSeconds<0?0:deltaSeconds;
            float duration=_settings.PlayerTransitionSeconds;
            float t=duration<=0?1f:_elapsed/duration;
            var oldById=(_from?.Players??_to.Players).ToDictionary(p=>p.PlayerId);
            var next=new List<MatchPitchPlayerState>();
            foreach(var p in _to.Players)
            {
                MatchPitchPlayerState old;
                MatchPitchPoint pos=oldById.TryGetValue(p.PlayerId,out old)
                    ? MatchPitchPoint.Lerp(old.Position,p.Position,t) : p.Position;
                next.Add(new MatchPitchPlayerState(p.PlayerId,p.PlayerName,p.IsHome,p.IsOnPitch,pos,p.Role,p.Focus));
            }
            MatchPitchPoint ball=MatchPitchPoint.Lerp(_from?.Ball??_to.Ball,_to.Ball,
                _settings.BallTransitionSeconds<=0?1f:_elapsed/_settings.BallTransitionSeconds);
            Current=new MatchPitchFrame(_to.Minute,ball,next,_to.HighlightedPlayerId,_to.HighlightedEvent);
            if(t>=1f)_from=_to;
            return Current;
        }
    }
}