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
        private bool jumpCutPending;

        // Clears the timers, for example after a teleport.
        public void Reset()
        {
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            jumpPending = false;
            canJump = false;
            jumpCutPending = false;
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
            jumpCutPending = true;
        }

        // Estimates the seconds left before the character lands, with the gravity that acts now.
        // The distance is measured from the capsule to the ground below.
        public float TimeToLand(MovementParams parameters, float speed, float distanceToGround)
        {
            float fallGravity = parameters.Gravity * parameters.fallGravityMultiplier;
            float fallDistance = distanceToGround;
            float fallSpeed = Mathf.Max(-speed, 0f);
            float time = 0f;

            if (speed > 0f)
            {
                float riseGravity = parameters.Gravity;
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
            jumpCutPending = true;
            return true;
        }

        // Returns the gravity that acts on the character: heavier when falling, the same for every jump.
        public float GetGravity(MovementParams parameters, float speed)
        {
            return speed < 0f ? parameters.Gravity * parameters.fallGravityMultiplier : parameters.Gravity;
        }

        // Applies gravity to the vertical speed and returns the new speed and the distance to travel.
        // The distance uses the average of the old and new speed, which keeps jump heights exact.
        public VerticalStep CalculateVerticalStep(MovementParams parameters, float currentSpeed, bool grounded, bool jumpHeld, float currentHeight, float deltaTime, float fallSpeedLimit = float.PositiveInfinity)
        {
            float limit = Mathf.Min(parameters.maxFallSpeed, fallSpeedLimit);
            float speed = Mathf.Max(currentSpeed, -limit);
            if (grounded)
            {
                jumpCutPending = false;
            }

            if (grounded && speed <= 0f)
            {
                speed = 0f;
            }

            // Only the speed of a jump is cut: upward speed from anywhere else, such as a platform, is left alone.
            if (speed > 0f && !jumpHeld && jumpCutPending)
            {
                speed = CutJump(parameters, speed, currentHeight);
            }

            float gravity = GetGravity(parameters, speed);

            float previousSpeed = speed;
            speed = Mathf.Max(speed - gravity * deltaTime, -limit);

            return new VerticalStep(speed, (previousSpeed + speed) * 0.5f * deltaTime);
        }

        // Reduces the upward speed once, when the button is released. The reduced speed still reaches
        // the minimum jump height, so even the shortest tap draws a full arc.
        private float CutJump(MovementParams parameters, float speed, float currentHeight)
        {
            jumpCutPending = false;

            float remaining = parameters.minJumpHeight - (currentHeight - jumpStartHeight);
            float required = remaining > 0f ? Mathf.Sqrt(2f * parameters.Gravity * remaining) : 0f;
            return Mathf.Min(speed, Mathf.Max(speed * parameters.jumpCutMultiplier, required));
        }
    }
}
