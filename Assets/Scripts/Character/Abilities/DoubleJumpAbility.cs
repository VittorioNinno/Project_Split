using UnityEngine;

namespace ProjectSplit.Character
{
    // Lets the character jump once more while in the air. The extra jump has its own height.
    [CreateAssetMenu(fileName = "DoubleJump", menuName = "Project Split/Abilities/Double Jump")]
    public class DoubleJumpAbility : AbilityDefinition
    {
        [Header("Jump")]
        [Tooltip("Height reached by the extra jump when the button is held, in units.")]
        [Min(0.01f)] public float jumpHeight = 2.2f;

        // Upward speed that makes the extra jump reach its height with the gravity of the given movement.
        public float LaunchSpeed(MovementParams movement)
        {
            return Mathf.Sqrt(2f * movement.Gravity * jumpHeight);
        }
    }
}
