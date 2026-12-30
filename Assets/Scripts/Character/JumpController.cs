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

        // Clears the timers, for example after a teleport.
        public void Reset()
        {
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
        }

        // Counts down the coyote time and the jump buffer.
        public void UpdateTimers(MovementParams parameters, bool grounded, bool jumpPressed, float deltaTime)
        {
            coyoteTimer = grounded ? parameters.coyoteTime : coyoteTimer - deltaTime;

            if (jumpPressed)
            {
                jumpBufferTimer = parameters.jumpBufferTime;
            }
            else
            {
                jumpBufferTimer -= deltaTime;
            }
        }

        // Starts a jump when one was requested and the character can still jump.
        public bool TryStartJump(MovementParams parameters, float currentHeight, out float jumpSpeed)
        {
            jumpSpeed = 0f;

            if (jumpBufferTimer <= 0f || coyoteTimer <= 0f)
            {
                return false;
            }

            jumpSpeed = parameters.JumpVelocity;
            jumpStartHeight = currentHeight;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            return true;
        }

        // Applies gravity to the vertical speed and returns the new speed and the distance to travel.
        // The distance uses the average of the old and new speed, which keeps jump heights exact.
        public VerticalStep CalculateVerticalStep(MovementParams parameters, float currentSpeed, bool grounded, bool jumpHeld, float currentHeight, float deltaTime)
        {
            float speed = currentSpeed;
            if (grounded && speed <= 0f)
            {
                speed = 0f;
            }

            float gravity = parameters.Gravity;

            if (speed > 0f && !jumpHeld)
            {
                // Released early: the jump still reaches the minimum height, then loses speed faster.
                float remaining = parameters.minJumpHeight - (currentHeight - jumpStartHeight);
                if (remaining > 0f)
                {
                    speed = Mathf.Min(speed, Mathf.Sqrt(2f * gravity * remaining));
                }
                else
                {
                    gravity *= parameters.fallGravityMultiplier;
                }
            }
            else if (speed < 0f)
            {
                gravity *= parameters.fallGravityMultiplier;
            }

            float previousSpeed = speed;
            speed = Mathf.Max(speed - gravity * deltaTime, -parameters.maxFallSpeed);

            return new VerticalStep(speed, (previousSpeed + speed) * 0.5f * deltaTime);
        }
    }
}
