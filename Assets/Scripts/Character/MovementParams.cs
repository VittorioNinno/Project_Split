using UnityEngine;

namespace ProjectSplit.Character
{
    // Tunable movement values. Edits made during Play mode apply immediately.
    [CreateAssetMenu(fileName = "MovementParams", menuName = "Project Split/Movement Params")]
    public class MovementParams : ScriptableObject
    {
        [Header("Run")]
        [Min(0f)] public float maxRunSpeed = 8f;
        [Min(0f)] public float groundAcceleration = 70f;
        [Min(0f)] public float groundDeceleration = 90f;
        [Min(0f)] public float airAcceleration = 45f;
        [Min(0f)] public float airDeceleration = 25f;

        [Header("Jump")]
        [Min(0.01f)] public float jumpHeight = 2.6f;
        [Min(0f)] public float minJumpHeight = 0.7f;
        [Min(0.05f)] public float timeToJumpApex = 0.4f;
        [Min(0f)] public float coyoteTime = 0.1f;
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Fall")]
        [Min(1f)] public float fallGravityMultiplier = 1.8f;
        [Min(0f)] public float maxFallSpeed = 25f;

        [Header("Collision")]
        [Range(0f, 80f)] public float maxSlopeAngle = 40f;
        [Min(0.001f)] public float skinWidth = 0.03f;
        [Min(0f)] public float groundCheckDistance = 0.05f;
        [Min(0f)] public float groundSnapDistance = 0.3f;

        // Gravity that makes the jump reach jumpHeight in timeToJumpApex seconds.
        public float Gravity => 2f * jumpHeight / (timeToJumpApex * timeToJumpApex);

        // Initial upward speed of a jump.
        public float JumpVelocity => 2f * jumpHeight / timeToJumpApex;

        // Upward speed cap applied when the jump button is released early.
        public float MinJumpVelocity => Mathf.Sqrt(2f * Gravity * Mathf.Min(minJumpHeight, jumpHeight));

        // Lowest surface normal Y that still counts as walkable ground.
        public float MinGroundNormalY => Mathf.Cos(maxSlopeAngle * Mathf.Deg2Rad);

        private void OnValidate()
        {
            minJumpHeight = Mathf.Min(minJumpHeight, jumpHeight);
        }
    }
}
