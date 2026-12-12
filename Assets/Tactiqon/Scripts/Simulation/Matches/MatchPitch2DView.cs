using System.Collections.Generic;
using UnityEngine;

namespace Tactiqon.Simulation.Matches
{
    /// <summary>Runtime-generated top-down 2D pitch. No external art assets are required.</summary>
    public sealed class MatchPitch2DView : MonoBehaviour
    {
        [SerializeField] private float pitchWidth = 100f;
        [SerializeField] private float pitchHeight = 64f;
        [SerializeField] private float playerSize = 2.2f;
        [SerializeField] private float ballSize = 0.9f;
        [SerializeField] private float eventPulseSeconds = 1.1f;

        private readonly Dictionary<string, SpriteRenderer> _markers = new Dictionary<string, SpriteRenderer>();
        private SpriteRenderer _ball;
        private Sprite _circle;
        private Sprite _square;
        private Material _lineMaterial;
        private bool _initialized;
        private MatchEventType? _lastHighlightedEvent;
        private int? _lastHighlightedEventMinute;
        private float _eventPulseStartedAt;

        private void Awake() { Initialize(); }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _circle = CreateSprite(true);
            _square = CreateSprite(false);
            Shader shader = Shader.Find("Sprites/Default");
            _lineMaterial = new Material(shader);

            var grass = new GameObject("Pitch Surface");
            grass.transform.SetParent(transform, false);
            var surface = grass.AddComponent<SpriteRenderer>();
            surface.sprite = _square;
            surface.color = new Color(0.12f, 0.42f, 0.20f, 1f);
            surface.sortingOrder = -10;
            grass.transform.localScale = new Vector3(pitchWidth, pitchHeight, 1f);

            DrawLine("Touchline", new Vector3(-pitchWidth / 2, -pitchHeight / 2, 0),
                new Vector3(pitchWidth / 2, -pitchHeight / 2, 0), new Vector3(pitchWidth / 2, pitchHeight / 2, 0),
                new Vector3(-pitchWidth / 2, pitchHeight / 2, 0), new Vector3(-pitchWidth / 2, -pitchHeight / 2, 0));
            DrawLine("Halfway", new Vector3(0, -pitchHeight / 2, 0), new Vector3(0, pitchHeight / 2, 0));
            DrawLine("Centre Circle", CirclePoints(Vector3.zero, pitchHeight * 0.12f, 40));
            DrawLine("Home Box", new Vector3(-pitchWidth / 2, -pitchHeight * 0.22f, 0),
                new Vector3(-pitchWidth / 2 + pitchWidth * 0.16f, -pitchHeight * 0.22f, 0),
                new Vector3(-pitchWidth / 2 + pitchWidth * 0.16f, pitchHeight * 0.22f, 0),
                new Vector3(-pitchWidth / 2, pitchHeight * 0.22f, 0));
            DrawLine("Away Box", new Vector3(pitchWidth / 2, -pitchHeight * 0.22f, 0),
                new Vector3(pitchWidth / 2 - pitchWidth * 0.16f, -pitchHeight * 0.22f, 0),
                new Vector3(pitchWidth / 2 - pitchWidth * 0.16f, pitchHeight * 0.22f, 0),
                new Vector3(pitchWidth / 2, pitchHeight * 0.22f, 0));

            float sixYardHalfHeight = pitchHeight * 0.105f;
            float boxDepth = pitchWidth * 0.16f;
            float sixYardDepth = pitchWidth * 0.055f;
            float homeGoalX = -pitchWidth / 2;
            float awayGoalX = pitchWidth / 2;
            DrawLine("Home Six Yard Box", new Vector3(homeGoalX, -sixYardHalfHeight, 0),
                new Vector3(homeGoalX + sixYardDepth, -sixYardHalfHeight, 0),
                new Vector3(homeGoalX + sixYardDepth, sixYardHalfHeight, 0),
                new Vector3(homeGoalX, sixYardHalfHeight, 0));
            DrawLine("Away Six Yard Box", new Vector3(awayGoalX, -sixYardHalfHeight, 0),
                new Vector3(awayGoalX - sixYardDepth, -sixYardHalfHeight, 0),
                new Vector3(awayGoalX - sixYardDepth, sixYardHalfHeight, 0),
                new Vector3(awayGoalX, sixYardHalfHeight, 0));
            DrawLine("Home Goal Frame", new Vector3(homeGoalX, -pitchHeight * 0.075f, 0),
                new Vector3(homeGoalX - pitchWidth * 0.025f, -pitchHeight * 0.075f, 0),
                new Vector3(homeGoalX - pitchWidth * 0.025f, pitchHeight * 0.075f, 0),
                new Vector3(homeGoalX, pitchHeight * 0.075f, 0));
            DrawLine("Away Goal Frame", new Vector3(awayGoalX, -pitchHeight * 0.075f, 0),
                new Vector3(awayGoalX + pitchWidth * 0.025f, -pitchHeight * 0.075f, 0),
                new Vector3(awayGoalX + pitchWidth * 0.025f, pitchHeight * 0.075f, 0),
                new Vector3(awayGoalX, pitchHeight * 0.075f, 0));
            DrawLine("Home Penalty Arc", ArcPoints(
                new Vector3(homeGoalX + boxDepth, 0, 0), pitchHeight * 0.12f, 32, true));
            DrawLine("Away Penalty Arc", ArcPoints(
                new Vector3(awayGoalX - boxDepth, 0, 0), pitchHeight * 0.12f, 32, false));
            DrawLine("Centre Spot", CirclePoints(Vector3.zero, 0.45f, 16));

            var ballObject = new GameObject("Match Ball");
            ballObject.transform.SetParent(transform, false);
            _ball = ballObject.AddComponent<SpriteRenderer>();
            _ball.sprite = _circle;
            _ball.color = Color.white;
            _ball.sortingOrder = 10;
            ballObject.transform.localScale = Vector3.one * ballSize;
        }

        public void Render(MatchPitchFrame frame)
        {
            if (frame == null) return;
            Initialize();

            var present = new HashSet<string>();
            foreach (var player in frame.Players)
            {
                present.Add(player.PlayerId);
                if (!_markers.TryGetValue(player.PlayerId, out var marker))
                {
                    var go = new GameObject("Player " + player.PlayerName);
                    go.transform.SetParent(transform, false);
                    marker = go.AddComponent<SpriteRenderer>();
                    marker.sprite = _circle;
                    marker.sortingOrder = 2;
                    _markers.Add(player.PlayerId, marker);
                }

                marker.enabled = player.IsOnPitch;
                marker.color = player.IsHome
                    ? new Color(0.95f, 0.36f, 0.12f, 1f)
                    : new Color(0.12f, 0.55f, 0.95f, 1f);
                marker.transform.localPosition = ToWorld(player.Position);
                marker.transform.localScale = Vector3.one * playerSize;
            }

            foreach (var pair in _markers)
                if (!present.Contains(pair.Key)) pair.Value.enabled = false;

            RenderBall(frame);
        }

        private void RenderBall(MatchPitchFrame frame)
        {
            _ball.transform.localPosition = ToWorld(frame.Ball);

            if (frame.HighlightedEvent != _lastHighlightedEvent ||
                frame.HighlightedEventMinute != _lastHighlightedEventMinute)
            {
                _lastHighlightedEvent = frame.HighlightedEvent;
                _lastHighlightedEventMinute = frame.HighlightedEventMinute;
                _eventPulseStartedAt = Time.time;
            }

            Color eventColor = Color.white;
            switch (frame.HighlightedEvent)
            {
                case MatchEventType.Goal: eventColor = new Color(1f, 0.72f, 0.18f, 1f); break;
                case MatchEventType.Shot: eventColor = new Color(1f, 0.92f, 0.42f, 1f); break;
                case MatchEventType.Save: eventColor = new Color(0.25f, 0.78f, 1f, 1f); break;
                case MatchEventType.Corner: eventColor = new Color(0.4f, 1f, 0.65f, 1f); break;
                case MatchEventType.KeyPass: eventColor = new Color(0.72f, 0.62f, 1f, 1f); break;
                case MatchEventType.Tackle: eventColor = new Color(1f, 0.48f, 0.3f, 1f); break;
            }

            float pulseDuration = Mathf.Max(0.1f, eventPulseSeconds);
            float pulseProgress = Mathf.Clamp01((Time.time - _eventPulseStartedAt) / pulseDuration);
            float pulse = 1f - pulseProgress;
            _ball.color = Color.Lerp(eventColor, Color.white, pulseProgress);
            _ball.transform.localScale = Vector3.one * ballSize * (1f + 0.5f * pulse);
        }

        private Vector3 ToWorld(MatchPitchPoint p) =>
            new Vector3((p.X - 0.5f) * pitchWidth, (p.Y - 0.5f) * pitchHeight, -0.2f);

        private void DrawLine(string label, params Vector3[] points)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.startWidth = 0.12f;
            line.endWidth = 0.12f;
            line.material = _lineMaterial;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.sortingOrder = -5;
        }

        private Vector3[] CirclePoints(Vector3 center, float radius, int segments)
        {
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = 2f * Mathf.PI * i / segments;
                points[i] = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
            }
            return points;
        }

        private Vector3[] ArcPoints(Vector3 center, float radius, int segments, bool rightHalf)
        {
            var points = new Vector3[segments + 1];
            float start = rightHalf ? -Mathf.PI / 2f : Mathf.PI / 2f;
            float direction = rightHalf ? 1f : -1f;
            for (int i = 0; i <= segments; i++)
            {
                float angle = start + direction * Mathf.PI * i / segments;
                points[i] = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
            }
            return points;
        }

        private Sprite CreateSprite(bool circle)
        {
            int size = circle ? 32 : 1;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inside = !circle || (x - size / 2f) * (x - size / 2f) +
                    (y - size / 2f) * (y - size / 2f) <= size * size * 0.22f;
                pixels[y * size + x] = inside ? Color.white : new Color(1, 1, 1, 0);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), circle ? size : 1f);
        }

        private void OnDestroy()
        {
            if (_circle != null) { Destroy(_circle.texture); Destroy(_circle); }
            if (_square != null) { Destroy(_square.texture); Destroy(_square); }
            if (_lineMaterial != null) Destroy(_lineMaterial);
        }
    }
}