using UnityEngine;

namespace ProjectSplit.Character
{
    // Calculates the horizontal speed. It holds no state: the motor owns the velocity.
    public static class RunController
    {
        // Returns the horizontal speed after one step of accelerating or decelerating.
        public static float CalculateSpeed(MovementParams parameters, float currentSpeed, float moveInput, bool grounded, float deltaTime)
        {
            float target = moveInput * parameters.maxRunSpeed;
            bool hasInput = Mathf.Abs(moveInput) > 0.01f;

            float rate;
            if (grounded)
            {
                rate = hasInput ? parameters.groundAcceleration : parameters.groundDeceleration;
            }
            else
            {
                rate = hasInput ? parameters.airAcceleration : parameters.airDeceleration;
            }

            return Mathf.MoveTowards(currentSpeed, target, rate * deltaTime);
        }
    }
}
