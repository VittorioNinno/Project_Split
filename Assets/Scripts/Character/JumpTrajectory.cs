using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Predicts a jump by running the same run and jump calculations the motor uses.
    public static class JumpTrajectory
    {
        private const int MaxSteps = 1000;

        // Simulates a jump on flat ground. The character starts at the origin already moving
        // at the speed given by moveInput. Optionally collects the path of the jump.
        public static JumpPrediction Simulate(MovementParams parameters, bool holdJump, float moveInput, float step, List<Vector2> path = null)
        {
            return Simulate(parameters, holdJump ? float.PositiveInfinity : 0f, moveInput, step, path);
        }

        // Same as above, but the jump button is held only for the given number of seconds.
        public static JumpPrediction Simulate(MovementParams parameters, float holdSeconds, float moveInput, float step, List<Vector2> path = null)
        {
            var jump = new JumpController();
            Vector2 position = Vector2.zero;
            Vector2 velocity = new Vector2(moveInput * parameters.maxRunSpeed, 0f);
            bool grounded = true;
            float time = 0f;
            float height = 0f;
            float timeToApex = 0f;

            path?.Clear();
            path?.Add(position);

            for (int i = 0; i < MaxSteps; i++)
            {
                jump.UpdateTimers(parameters, grounded, i == 0, step);
                velocity.x = RunController.CalculateSpeed(parameters, velocity.x, moveInput, grounded, step);

                if (jump.TryStartJump(parameters, position.y, out float jumpSpeed))
                {
                    velocity.y = jumpSpeed;
                    grounded = false;
                }
                else if (grounded)
                {
                    break;
                }

                VerticalStep verticalStep = jump.CalculateVerticalStep(parameters, velocity.y, grounded, time < holdSeconds, position.y, step);
                velocity.y = verticalStep.Speed;
                position += new Vector2(velocity.x * step, verticalStep.Distance);
                time += step;

                if (position.y > height)
                {
                    height = position.y;
                    timeToApex = time;
                }

                if (position.y <= 0f)
                {
                    position.y = 0f;
                    path?.Add(position);
                    break;
                }

                path?.Add(position);
            }

            return new JumpPrediction(height, timeToApex, time, position.x);
        }
    }
}
