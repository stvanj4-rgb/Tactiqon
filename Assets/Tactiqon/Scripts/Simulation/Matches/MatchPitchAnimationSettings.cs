namespace Tactiqon.Simulation.Matches
{
    public sealed class MatchPitchAnimationSettings
    {
        public float PlayerTransitionSeconds { get; }
        public float BallTransitionSeconds { get; }
        public float EventHoldSeconds { get; }
        public float CameraFollowStrength { get; }
        public MatchPitchAnimationSettings(float playerSeconds=0.65f,float ballSeconds=0.35f,
            float eventHoldSeconds=1.1f,float cameraFollowStrength=0.6f)
        {
            PlayerTransitionSeconds=Clamp(playerSeconds,0.05f,5f);
            BallTransitionSeconds=Clamp(ballSeconds,0.05f,3f);
            EventHoldSeconds=Clamp(eventHoldSeconds,0f,5f);
            CameraFollowStrength=Clamp(cameraFollowStrength,0f,1f);
        }
        private static float Clamp(float v,float min,float max)=>v<min?min:v>max?max:v;
    }
}