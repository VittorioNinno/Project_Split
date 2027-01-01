namespace ProjectSplit.Character
{
    // Something the Stabilize ability can calm. The ability finds it through the colliders in its reach.
    public interface IStabilizable
    {
        // False when the object ignores the ability, for example a moving platform that is not set to be stopped.
        bool AcceptsStabilize { get; }

        // Stabilizes the object for the given time, which starts when it reaches its ordered position.
        void Stabilize(float duration);
    }
}
