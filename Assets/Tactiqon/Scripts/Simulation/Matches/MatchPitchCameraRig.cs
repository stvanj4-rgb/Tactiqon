using UnityEngine;
namespace Tactiqon.Simulation.Matches
{
    public enum MatchPitchCameraMode { FullPitch, FollowBall, Tactical }
    /// <summary>Orthographic camera framing and zoom presets for portrait or landscape match views.</summary>
    public sealed class MatchPitchCameraRig : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float fullPitchSize=37f;
        [SerializeField] private float tacticalSize=29f;
        [SerializeField] private float followSize=23f;
        [SerializeField] private float followSmooth=4f;
        private MatchPitchCameraMode _mode=MatchPitchCameraMode.FullPitch;
        private Vector3 _target;
        public MatchPitchCameraMode Mode=>_mode;
        private void Awake()
        {
            if(targetCamera==null)targetCamera=GetComponent<Camera>();
            if(targetCamera!=null)targetCamera.orthographic=true;
            _target=transform.position;
        }
        public void SetMode(MatchPitchCameraMode mode){_mode=mode;}
        public void SetPresentationVisible(bool visible)
        {
            if (targetCamera != null) targetCamera.enabled = visible;
        }
        public void SetFollowPoint(MatchPitchPoint point)
        { _target=new Vector3((point.X-0.5f)*100f,(point.Y-0.5f)*64f,transform.position.z); }
        private void LateUpdate()
        {
            if(targetCamera==null)return;
            float fittedFullPitch=targetCamera.aspect<=0.01f?fullPitchSize:Mathf.Max(fullPitchSize,50f/targetCamera.aspect);
            float size=_mode==MatchPitchCameraMode.FullPitch?fittedFullPitch:
                _mode==MatchPitchCameraMode.Tactical?tacticalSize:followSize;
            targetCamera.orthographicSize=Mathf.Lerp(targetCamera.orthographicSize,size,Time.deltaTime*followSmooth);
            Vector3 desired=_mode==MatchPitchCameraMode.FullPitch?new Vector3(0,0,transform.position.z):_target;
            transform.position=Vector3.Lerp(transform.position,desired,Time.deltaTime*followSmooth);
        }
    }
}