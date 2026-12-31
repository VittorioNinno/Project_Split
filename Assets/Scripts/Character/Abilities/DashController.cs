using UnityEngine;

namespace ProjectSplit.Character
{
    // Keeps track of the dash of one character: the dash itself, its cooldown, the one allowed per flight,
    // and the loss of the extra speed once the dash is over.
    // It belongs to the character, so changing personality does not restore the dash.
    public class DashController
    {
        private const float TimerMargin = 0.0001f;

        private bool active;
        private float timer;
        private int direction = 1;
        private float speed;
        private float cooldownTimer;
        private bool spentInAir;
        private bool decaying;
        private float decelerationOnGround;
        private float decelerationInAir;
        private int facing = 1;

        public bool IsActive => active;
        public int Direction => direction;
        public float Speed => speed;
        public bool IsSpent => spentInAir;
        public bool IsDecaying => decaying;
        public float CooldownLeft => cooldownTimer;

        // Remembers the last horizontal direction the player pressed, used when no direction is held.
        public void ObserveInput(float moveInput)
        {
            if (Mathf.Abs(moveInput) > 0.01f)
            {
                facing = moveInput > 0f ? 1 : -1;
            }
        }

        // Counts down the dash and its cooldown. A finished dash starts losing its extra speed.
        public void Tick(float deltaTime)
        {
            cooldownTimer = Mathf.Max(cooldownTimer - deltaTime, 0f);

            if (!active)
            {
                return;
            }

            timer -= deltaTime;
            if (timer <= TimerMargin)
            {
                End();
            }
        }

        // Starts a dash if the ability allows it. A dash from the ground does not use the one of the flight.
        public bool TryStart(DashAbility ability, bool grounded, float moveInput)
        {
            if (ability == null || active || cooldownTimer > 0f || (!grounded && spentInAir))
            {
                return false;
            }

            active = true;
            decaying = false;
            timer = ability.duration;
            speed = ability.speed;
            cooldownTimer = ability.cooldown;
            decelerationOnGround = ability.exitDecelerationOnGround;
            decelerationInAir = ability.exitDecelerationInAir;
            direction = Mathf.Abs(moveInput) > 0.01f ? (moveInput > 0f ? 1 : -1) : facing;

            if (!grounded)
            {
                spentInAir = true;
            }

            return true;
        }

        // Ends the dash and keeps the speed, which is then lost gradually.
        public void End()
        {
            if (!active)
            {
                return;
            }

            active = false;
            decaying = true;
        }

        // Ends the dash and the loss of speed at once, for example when a wall stops it or a wall jump takes over.
        public void Cancel()
        {
            active = false;
            decaying = false;
        }

        // Lowers the extra horizontal speed toward the normal top speed. The loss stops when the player
        // presses the opposite direction or the speed is back to normal. Returns the new speed.
        public float ApplyDecay(float horizontalSpeed, float topSpeed, float moveInput, bool grounded, float deltaTime)
        {
            if (!decaying)
            {
                return horizontalSpeed;
            }

            bool pressingOpposite = Mathf.Abs(moveInput) > 0.01f && Mathf.Sign(moveInput) != Mathf.Sign(horizontalSpeed);
            if (pressingOpposite || Mathf.Abs(horizontalSpeed) <= topSpeed)
            {
                decaying = false;
                return horizontalSpeed;
            }

            float rate = grounded ? decelerationOnGround : decelerationInAir;
            float result = Mathf.MoveTowards(horizontalSpeed, Mathf.Sign(horizontalSpeed) * topSpeed, rate * deltaTime);

            if (Mathf.Abs(result) <= topSpeed + TimerMargin)
            {
                decaying = false;
            }

            return result;
        }

        // Makes the dash of the next flight available again.
        public void RestoreOnGround()
        {
            spentInAir = false;
        }
    }
}
