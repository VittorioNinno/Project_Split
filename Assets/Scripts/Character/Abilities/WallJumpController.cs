using UnityEngine;

namespace ProjectSplit.Character
{
    // Keeps track of the walls touched by one character and of its wall jumps.
    // It belongs to the character: the last wall side and the control lock survive a personality change.
    // A side is -1 for the left wall and +1 for the right wall, 0 for none.
    public class WallJumpController
    {
        private int contactSide;
        private int lastContactSide;
        private float timeSinceContact = float.PositiveInfinity;
        private int lastJumpSide;
        private float lockTimer;

        // Side of the wall touched now, or 0.
        public int ContactSide => contactSide;

        // Side of the wall used by the last wall jump, or 0 once it was released.
        public int LastJumpSide => lastJumpSide;

        // True while the horizontal control is ignored after a wall jump.
        public bool IsControlLocked => lockTimer > 0f;

        // Updates the timers and the wall contact. The wall side is 0 when walls are not being checked.
        public void Update(bool grounded, int wallSide, float deltaTime)
        {
            lockTimer = Mathf.Max(lockTimer - deltaTime, 0f);
            contactSide = wallSide;

            if (grounded)
            {
                RestoreOnGround();
                return;
            }

            if (wallSide == 0)
            {
                timeSinceContact += deltaTime;
                return;
            }

            lastContactSide = wallSide;
            timeSinceContact = 0f;

            // Touching the opposite wall allows jumping from the side that was used before.
            if (wallSide != lastJumpSide)
            {
                lastJumpSide = 0;
            }
        }

        // Forgets the walls used and touched, and ends the control lock. Called as soon as the character lands.
        public void RestoreOnGround()
        {
            contactSide = 0;
            lastContactSide = 0;
            timeSinceContact = float.PositiveInfinity;
            lastJumpSide = 0;
            lockTimer = 0f;
        }

        // Highest downward speed while sliding on a wall, or infinity when the character is not sliding.
        // Sliding needs the character to fall while pressing toward the wall.
        public float GetSlideLimit(WallJumpAbility ability, float moveInput, float verticalSpeed)
        {
            bool pressingTowardWall = contactSide != 0 && Mathf.Sign(moveInput) == contactSide && Mathf.Abs(moveInput) > 0f;

            if (ability == null || !pressingTowardWall || verticalSpeed >= 0f || IsControlLocked)
            {
                return float.PositiveInfinity;
            }

            return ability.slideSpeed;
        }

        // Jumps away from the wall if one is close enough and was not used already. Returns the new velocity.
        public bool TryJump(WallJumpAbility ability, MovementParams movement, out Vector2 velocity)
        {
            velocity = Vector2.zero;

            if (ability == null)
            {
                return false;
            }

            bool nearWall = lastContactSide != 0 && timeSinceContact <= ability.coyoteTime;
            if (!nearWall || lastContactSide == lastJumpSide)
            {
                return false;
            }

            velocity = new Vector2(-lastContactSide * ability.pushSpeed, ability.LaunchSpeed(movement));
            lastJumpSide = lastContactSide;
            lockTimer = ability.controlLockTime;
            return true;
        }
    }
}
