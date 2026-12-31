using UnityEngine;

namespace ProjectSplit.Character
{
    // Handles jump timing and vertical motion. It keeps the timers but never the velocity:
    // the motor owns the velocity and passes it in.
    public class JumpController
    {
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float jumpStartHeight;
        private bool jumpPending;
        private bool canJump;

        // Clears the timers, for example after a teleport.
        public void Reset()
        {
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            jumpPending = false;
            canJump = false;
        }

        // True while a jump press is still remembered and was not used.
        public bool HasPendingPress => jumpPending;

        // Starts a jump in the air from the current height. It uses up the remembered press.
        public void BeginAirJump(float currentHeight)
        {
            jumpStartHeight = currentHeight;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            jumpPending = false;
            canJump = false;
        }

        // Estimates the seconds left before the character lands, with the gravity that acts now.
        // The distance is measured from the capsule to the ground below.
        public float TimeToLand(MovementParams parameters, float speed, bool jumpHeld, float currentHeight, float distanceToGround)
        {
            float fallGravity = parameters.Gravity * parameters.fallGravityMultiplier;
            float fallDistance = distanceToGround;
            float fallSpeed = Mathf.Max(-speed, 0f);
            float time = 0f;

            if (speed > 0f)
            {
                float riseGravity = GetGravity(parameters, speed, jumpHeld, currentHeight);
                time = speed / riseGravity;
                fallDistance += speed * speed / (2f * riseGravity);
                fallSpeed = 0f;
            }

            float maxSpeed = Mathf.Max(parameters.maxFallSpeed, 0.01f);
            float accelerationTime = Mathf.Max(maxSpeed - fallSpeed, 0f) / fallGravity;
            float accelerationDistance = fallSpeed * accelerationTime + 0.5f * fallGravity * accelerationTime * accelerationTime;

            if (fallDistance <= accelerationDistance)
            {
                return time + (-fallSpeed + Mathf.Sqrt(fallSpeed * fallSpeed + 2f * fallGravity * fallDistance)) / fallGravity;
            }

            return time + accelerationTime + (fallDistance - accelerationDistance) / maxSpeed;
        }

        // Keeps the jump measurements correct when the character is moved up or down during a jump.
        public void ShiftReference(float heightChange)
        {
            jumpStartHeight += heightChange;
        }

        // Counts down the coyote time and the jump buffer.
        // A jump is always possible from the ground and a press is always seen on the step it happens,
        // even when the coyote time or the jump buffer is 0.
        public void UpdateTimers(MovementParams parameters, bool grounded, bool jumpPressed, float deltaTime)
        {
            coyoteTimer = grounded ? parameters.coyoteTime : coyoteTimer - deltaTime;
            canJump = grounded || coyoteTimer > 0f;

            if (jumpPressed)
            {
                jumpBufferTimer = parameters.jumpBufferTime;
                jumpPending = true;
            }
            else
            {
                jumpBufferTimer -= deltaTime;
                jumpPending = jumpBufferTimer > 0f;
            }
        }

        // Starts a jump when one was requested and the character can still jump.
        public bool TryStartJump(MovementParams parameters, float currentHeight, out float jumpSpeed)
        {
            jumpSpeed = 0f;

            if (!jumpPending || !canJump)
            {
                return false;
            }

            jumpSpeed = parameters.JumpVelocity;
            jumpStartHeight = currentHeight;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            jumpPending = false;
            canJump = false;
            return true;
        }

        // Returns the gravity that acts on the character at this moment.
        // It is heavier when falling, and heavier still when rising after the jump button was released past the minimum height.
        public float GetGravity(MovementParams parameters, float speed, bool jumpHeld, float currentHeight)
        {
            float gravity = parameters.Gravity;

            if (speed < 0f)
            {
                return gravity * parameters.fallGravityMultiplier;
            }

            if (speed > 0f && !jumpHeld && parameters.minJumpHeight - (currentHeight - jumpStartHeight) <= 0f)
            {
                return gravity * parameters.releaseGravityMultiplier;
            }

            return gravity;
        }

        // Applies gravity to the vertical speed and returns the new speed and the distance to travel.
        // The distance uses the average of the old and new speed, which keeps jump heights exact.
        public VerticalStep CalculateVerticalStep(MovementParams parameters, float currentSpeed, bool grounded, bool jumpHeld, float currentHeight, float deltaTime, float fallSpeedLimit = float.PositiveInfinity)
        {
            float limit = Mathf.Min(parameters.maxFallSpeed, fallSpeedLimit);
            float speed = Mathf.Max(currentSpeed, -limit);
            if (grounded && speed <= 0f)
            {
                speed = 0f;
            }

            if (speed > 0f && !jumpHeld)
            {
                // Released early: the jump still reaches the minimum height, then loses speed faster.
                float remaining = parameters.minJumpHeight - (currentHeight - jumpStartHeight);
                if (remaining > 0f)
                {
                    speed = Mathf.Min(speed, Mathf.Sqrt(2f * parameters.Gravity * remaining));
                }
            }

            float gravity = GetGravity(parameters, speed, jumpHeld, currentHeight);

            float previousSpeed = speed;
            speed = Mathf.Max(speed - gravity * deltaTime, -limit);

            return new VerticalStep(speed, (previousSpeed + speed) * 0.5f * deltaTime);
        }
    }
}
