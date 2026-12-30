namespace ProjectSplit.Character
{
    // The result of one vertical step: the new speed and the distance to travel.
    public readonly struct VerticalStep
    {
        public VerticalStep(float speed, float distance)
        {
            Speed = speed;
            Distance = distance;
        }

        public float Speed { get; }
        public float Distance { get; }
    }
}
