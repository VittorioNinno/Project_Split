using UnityEngine;

namespace ProjectSplit.Character
{
    // Lowers extra horizontal speed, such as the one left by a dash or taken from a moving platform,
    // until it is back to the normal top speed. It holds no velocity: the caller passes the speed in.
    public class SpeedFade
    {
        private const float Margin = 0.0001f;

        private bool active;
        private float decelerationOnGround;
        private float decelerationInAir;

        // True while the extra speed is being lost.
        public bool IsActive => active;

        // Starts losing the extra speed at the given rates.
        public void Begin(float decelerationOnGround, float decelerationInAir)
        {
            this.decelerationOnGround = decelerationOnGround;
            this.decelerationInAir = decelerationInAir;
            active = true;
        }

        // Stops the loss of speed at once.
        public void Cancel()
        {
            active = false;
        }

        // Lowers the speed toward the top speed. The loss stops when the player presses the opposite direction
        // or the speed is back to normal. Returns the new speed.
        public float Apply(float horizontalSpeed, float topSpeed, float moveInput, bool grounded, float deltaTime)
        {
            if (!active)
            {
                return horizontalSpeed;
            }

            bool pressingOpposite = Mathf.Abs(moveInput) > 0.01f && Mathf.Sign(moveInput) != Mathf.Sign(horizontalSpeed);
            if (pressingOpposite || Mathf.Abs(horizontalSpeed) <= topSpeed)
            {
                active = false;
                return horizontalSpeed;
            }

            float rate = grounded ? decelerationOnGround : decelerationInAir;
            float result = Mathf.MoveTowards(horizontalSpeed, Mathf.Sign(horizontalSpeed) * topSpeed, rate * deltaTime);

            if (Mathf.Abs(result) <= topSpeed + Margin)
            {
                active = false;
            }

            return result;
        }
    }
}
