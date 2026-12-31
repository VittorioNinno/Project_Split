using UnityEngine;

namespace ProjectSplit.Character
{
    // Lets the character slide slowly down a wall and jump away from it.
    [CreateAssetMenu(fileName = "WallJump", menuName = "Project Split/Abilities/Wall Jump")]
    public class WallJumpAbility : AbilityDefinition
    {
        [Header("Jump")]
        [Tooltip("Horizontal speed given away from the wall, in units per second.")]
        [Min(0f)] public float pushSpeed = 8f;

        [Tooltip("Height reached by the wall jump when the button is held, in units.")]
        [Min(0.01f)] public float jumpHeight = 2.4f;

        [Tooltip("Seconds after the jump during which the horizontal control is ignored.")]
        [Min(0f)] public float controlLockTime = 0.2f;

        [Tooltip("Seconds after leaving a wall during which the wall jump is still allowed.")]
        [Min(0f)] public float coyoteTime = 0.1f;

        [Header("Slide")]
        [Tooltip("Highest downward speed while falling and pressing toward the wall, in units per second.")]
        [Min(0f)] public float slideSpeed = 3f;

        [Header("Wall detection")]
        [Tooltip("Largest tilt from vertical, in degrees, for a surface to count as a wall. Steeper slopes and ceilings are ignored.")]
        [Range(0f, 45f)] public float maxWallAngle = 15f;

        [Tooltip("How far to the side a wall is detected, in units.")]
        [Min(0.01f)] public float checkDistance = 0.05f;

        // Upward speed that makes the wall jump reach its height with the gravity of the given movement.
        public float LaunchSpeed(MovementParams movement)
        {
            return Mathf.Sqrt(2f * movement.Gravity * jumpHeight);
        }
    }
}
