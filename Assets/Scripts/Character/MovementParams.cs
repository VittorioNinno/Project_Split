using UnityEngine;

namespace ProjectSplit.Character
{
    // Tunable movement values. Edits made during Play mode apply immediately.
    [CreateAssetMenu(fileName = "MovementParams", menuName = "Project Split/Movement Params")]
    public class MovementParams : ScriptableObject
    {
        [Header("Run")]
        [Tooltip("Top horizontal speed, in units per second.")]
        [Min(0f)] public float maxRunSpeed = 8f;

        [Tooltip("How fast the speed grows on the ground while a direction is held, in units per second squared.")]
        [Min(0f)] public float groundAcceleration = 70f;

        [Tooltip("How fast the speed drops on the ground when no direction is held, in units per second squared.")]
        [Min(0f)] public float groundDeceleration = 90f;

        [Tooltip("How fast the speed grows in the air while a direction is held, in units per second squared.")]
        [Min(0f)] public float airAcceleration = 45f;

        [Tooltip("How fast the speed drops in the air when no direction is held, in units per second squared.")]
        [Min(0f)] public float airDeceleration = 25f;

        [Header("Jump")]
        [Tooltip("Height reached when the jump button is held for the whole jump, in units.")]
        [Min(0.01f)] public float jumpHeight = 2.6f;

        [Tooltip("Height reached when the jump button is released right away, in units.")]
        [Min(0f)] public float minJumpHeight = 0.7f;

        [Tooltip("Seconds a full jump takes to reach its highest point. It sets the gravity.")]
        [Min(0.05f)] public float timeToJumpApex = 0.4f;

        [Tooltip("Share of the upward speed kept when the jump button is released while rising. The cut happens once; it never takes the jump below the minimum height. Lower values make short taps shorter.")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.4f;

        [Tooltip("Seconds after leaving the ground during which a jump is still allowed.")]
        [Min(0f)] public float coyoteTime = 0.1f;

        [Tooltip("Seconds a jump press is remembered before landing.")]
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Fall")]
        [Tooltip("Gravity multiplier applied while falling, the same for short and long jumps. Higher values make the fall snappier.")]
        [Min(1f)] public float fallGravityMultiplier = 1.8f;

        [Tooltip("Highest downward speed, in units per second.")]
        [Min(0f)] public float maxFallSpeed = 25f;

        [Header("Collision")]
        [Tooltip("Steepest surface angle, in degrees, that still counts as ground.")]
        [Range(0f, 80f)] public float maxSlopeAngle = 40f;

        [Tooltip("Gap kept between the capsule and surfaces, in units.")]
        [Min(0.001f)] public float skinWidth = 0.03f;

        [Tooltip("How far below the feet the ground is detected while in the air, in units.")]
        [Min(0f)] public float groundCheckDistance = 0.05f;

        [Tooltip("How far below the feet the character is pulled back to the ground, to stay attached on slopes, in units.")]
        [Min(0f)] public float groundSnapDistance = 0.3f;

        [Header("Moving platforms")]
        [Tooltip("Speed lost per second on the ground by the speed taken from a moving platform, while it is above the top speed.")]
        [Min(0f)] public float platformSpeedDecelerationOnGround = 40f;

        [Tooltip("Speed lost per second in the air by the speed taken from a moving platform, while it is above the top speed.")]
        [Min(0f)] public float platformSpeedDecelerationInAir = 12f;

        [Tooltip("Speed, in units per second, with which the character slides off the top of a platform that is too fast to stand on.")]
        [Min(0f)] public float slipOffSpeed = 3f;

        [Tooltip("Distance the character is moved to free itself when a platform presses it against something. If this is not enough, the character goes back to the respawn point.")]
        [Range(0f, 0.5f)] public float squeezeNudgeDistance = 0.2f;

        // Gravity that makes the jump reach jumpHeight in timeToJumpApex seconds.
        public float Gravity => 2f * jumpHeight / (timeToJumpApex * timeToJumpApex);

        // Initial upward speed of a jump.
        public float JumpVelocity => 2f * jumpHeight / timeToJumpApex;

        // Lowest surface normal Y that still counts as walkable ground.
        public float MinGroundNormalY => Mathf.Cos(maxSlopeAngle * Mathf.Deg2Rad);

        // A full jump at top speed, predicted with the same calculations the motor uses.
        public JumpPrediction FullJump => JumpTrajectory.Simulate(this, true, 1f, Time.fixedDeltaTime);

        // The shortest jump at top speed, predicted with the same calculations the motor uses.
        public JumpPrediction ShortJump => JumpTrajectory.Simulate(this, false, 1f, Time.fixedDeltaTime);

        private void OnValidate()
        {
            minJumpHeight = Mathf.Min(minJumpHeight, jumpHeight);
        }
    }
}
