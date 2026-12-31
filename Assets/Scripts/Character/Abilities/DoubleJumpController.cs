namespace ProjectSplit.Character
{
    // Keeps track of the double jump of one character: one per flight, restored on the ground.
    // It belongs to the character, so changing personality does not restore it.
    public class DoubleJumpController
    {
        private bool spent;

        public bool IsSpent => spent;

        // Restores the double jump while the character is on the ground.
        public void Update(bool grounded)
        {
            if (grounded)
            {
                spent = false;
            }
        }

        // Spends the double jump if it is still available and returns the new upward speed.
        public bool TryUse(DoubleJumpAbility ability, MovementParams movement, out float speed)
        {
            speed = 0f;

            if (ability == null || spent)
            {
                return false;
            }

            spent = true;
            speed = ability.LaunchSpeed(movement);
            return true;
        }
    }
}
