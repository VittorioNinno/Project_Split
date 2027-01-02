using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // The best flat flight of a character that uses its double jump at the best moment, with an optional ceiling.
    // It reproduces the jump and the gravity of the motor, with the second jump giving a fixed upward speed.
    public readonly struct DoubleJumpFlight
    {
        private const float Step = 0.002f;
        private const float PressStep = 0.01f;

        private DoubleJumpFlight(float duration, float height)
        {
            Duration = duration;
            Height = height;
        }

        // Seconds from take-off to landing.
        public float Duration { get; }

        // Highest feet height reached above the take-off.
        public float Height { get; }

        // Tries to press the double jump at every moment of the first jump and keeps the longest flight.
        // The ceilingHeight is the highest the feet can go before the head hits the ceiling.
        public static DoubleJumpFlight Measure(MovementParams movement, float secondJumpHeight, float ceilingHeight)
        {
            float gravity = movement.Gravity;
            float fallGravity = gravity * movement.fallGravityMultiplier;
            float firstSpeed = Mathf.Sqrt(2f * gravity * movement.jumpHeight);
            float secondSpeed = Mathf.Sqrt(2f * gravity * secondJumpHeight);
            float longest = 0f;
            float highest = 0f;

            for (float press = 0f; press < 2f; press += PressStep)
            {
                float height = 0f;
                float speed = firstSpeed;
                float time = 0f;
                float top = 0f;
                bool pressed = false;

                while (time < 0.05f || height > 0f)
                {
                    if (!pressed && time >= press)
                    {
                        speed = secondSpeed;
                        pressed = true;
                    }

                    speed -= (speed > 0f ? gravity : fallGravity) * Step;
                    height += speed * Step;
                    time += Step;

                    if (height > ceilingHeight)
                    {
                        height = ceilingHeight;
                        speed = Mathf.Min(speed, 0f);
                    }

                    top = Mathf.Max(top, height);
                }

                longest = Mathf.Max(longest, time);
                highest = Mathf.Max(highest, top);
            }

            return new DoubleJumpFlight(longest, highest);
        }
    }
}
