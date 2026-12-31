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
