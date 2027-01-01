namespace ProjectSplit.Character
{
    // Something the Stabilize ability can calm. The ability finds it through the colliders in its reach.
    public interface IStabilizable
    {
        // Stabilizes the object for the given time, which starts when it reaches its ordered position.
        void Stabilize(float duration);
    }
}
