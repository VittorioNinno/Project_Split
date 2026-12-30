namespace ProjectSplit.Character
{
    // The outcome of a simulated jump on flat ground.
    public readonly struct JumpPrediction
    {
        public JumpPrediction(float height, float timeToApex, float duration, float distance)
        {
            Height = height;
            TimeToApex = timeToApex;
            Duration = duration;
            Distance = distance;
        }

        // Highest point reached above the starting height.
        public float Height { get; }

        // Seconds from take-off to the highest point.
        public float TimeToApex { get; }

        // Seconds from take-off to landing.
        public float Duration { get; }

        // Horizontal distance covered between take-off and landing.
        public float Distance { get; }

        // Seconds from the highest point to landing.
        public float FallTime => Duration - TimeToApex;
    }
}
