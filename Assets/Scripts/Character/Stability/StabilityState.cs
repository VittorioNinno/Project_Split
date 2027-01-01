namespace ProjectSplit.Character
{
    // Where a stabilizable object is in its cycle of instability.
    public enum StabilityState
    {
        // Moving with its full strength.
        Unstable,

        // Going to the ordered position. The stable time starts when it gets there.
        Settling,

        // Still at the ordered position.
        Stable,

        // Moving again, with a strength that grows from zero.
        Destabilizing
    }
}
