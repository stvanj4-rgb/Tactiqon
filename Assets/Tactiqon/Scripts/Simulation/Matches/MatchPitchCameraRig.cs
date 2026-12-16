using UnityEngine;

namespace Tactiqon.Simulation.Matches
{
    public enum MatchPitchCameraMode { FullPitch, FollowBall, Tactical }

    /// <summary>
    /// Orthographic camera framing for mobile and desktop. Important match events briefly
    /// override the selected framing to focus the relevant goal-area or challenge zone.
    /// </summary>
    public sealed class MatchPitchCameraRig : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float fullPitchSize = 37f;
        [SerializeField] private float tacticalSize = 29f;
        [SerializeField] private float followSize = 23f;
        [SerializeField] private float followSmooth = 4f;

        private MatchPitchCameraMode _mode = MatchPitchCameraMode.FullPitch;
        private Vector3 _target;
        private Vector3 _eventTarget;
        private float _eventFocusRemaining;
        private float _eventZoomSize;
        private bool _hasEventFocus;

        public MatchPitchCameraMode Mode => _mode;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (targetCamera != null) targetCamera.orthographic = true;
            _target = transform.position;
            _eventTarget = _target;
        }

        public void SetMode(MatchPitchCameraMode mode)
        {
            _mode = mode;
        }

        public void SetPresentationVisible(bool visible)
        {
            if (targetCamera != null) targetCamera.enabled = visible;
        }

        public void SetFollowPoint(MatchPitchPoint point)
        {
            _target = ToWorld(point);
        }

        public void FocusEvent(MatchPitchPoint point, MatchEventType eventType,
            float holdSeconds, float strength)
        {
            float targetZoom;
            switch (eventType)
            {
                case MatchEventType.Goal: targetZoom = 17f; break;
                case MatchEventType.Shot: targetZoom = 19f; break;
                case MatchEventType.Save: targetZoom = 19f; break;
                case MatchEventType.Corner: targetZoom = 22f; break;
                case MatchEventType.KeyPass: targetZoom = 22f; break;
                case MatchEventType.Tackle: targetZoom = 25f; break;
                default: return;
            }

            _eventTarget = ToWorld(point);
            _eventZoomSize = targetZoom;
            _eventFocusRemaining = Mathf.Clamp(holdSeconds, 0.35f, 4f);
            _hasEventFocus = true;
            _eventZoomStrength = Mathf.Clamp01(strength);
        }

        private float _eventZoomStrength;

        private Vector3 ToWorld(MatchPitchPoint point)
        {
            return new Vector3((point.X - 0.5f) * 100f,
                (point.Y - 0.5f) * 64f, transform.position.z);
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            float fittedFullPitch = targetCamera.aspect <= 0.01f
                ? fullPitchSize : Mathf.Max(fullPitchSize, 50f / targetCamera.aspect);
            float modeSize = _mode == MatchPitchCameraMode.FullPitch ? fittedFullPitch :
                _mode == MatchPitchCameraMode.Tactical ? tacticalSize : followSize;

            if (_hasEventFocus)
            {
                _eventFocusRemaining -= Time.deltaTime;
                if (_eventFocusRemaining <= 0f) _hasEventFocus = false;
            }

            float desiredSize = _hasEventFocus
                ? Mathf.Lerp(modeSize, _eventZoomSize, _eventZoomStrength)
                : modeSize;
            Vector3 desiredPosition = _hasEventFocus
                ? _eventTarget
                : _mode == MatchPitchCameraMode.FullPitch
                    ? new Vector3(0f, 0f, transform.position.z)
                    : _target;

            float blend = 1f - Mathf.Exp(-Mathf.Max(0.01f, followSmooth) * Time.deltaTime);
            targetCamera.orthographicSize = Mathf.Lerp(targetCamera.orthographicSize, desiredSize, blend);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        }
    }
}