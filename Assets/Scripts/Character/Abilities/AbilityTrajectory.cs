using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Predicts the path of an ability jump by running the same calculations the motor uses.
    public static class AbilityTrajectory
    {
        private const int MaxSteps = 1000;

        // Path of a double jump made at the highest point of a full jump, with the direction held to the right.
        // The path starts at the apex of the first jump, measured from the take-off point.
        public static void SimulateDoubleJump(MovementParams movement, DoubleJumpAbility ability, float step, List<Vector2> path)
        {
            var firstJump = new List<Vector2>();
            JumpTrajectory.Simulate(movement, true, 1f, step, firstJump);

            Vector2 position = Vector2.zero;
            foreach (Vector2 point in firstJump)
            {
                if (point.y >= position.y)
                {
                    position = point;
                }
            }

            var jump = new JumpController();
            jump.BeginAirJump(position.y);
            Vector2 velocity = new Vector2(movement.maxRunSpeed, ability.LaunchSpeed(movement));

            Fly(movement, jump, position, velocity, 1f, 0f, 0f, step, path);
        }

        // Path of a wall jump away from a wall on the left, with the direction held away from the wall.
        // The path starts at the wall and ends when it comes back to the starting height.
        public static void SimulateWallJump(MovementParams movement, WallJumpAbility ability, float step, List<Vector2> path)
        {
            var jump = new JumpController();
            jump.BeginAirJump(0f);
            Vector2 velocity = new Vector2(ability.pushSpeed, ability.LaunchSpeed(movement));

            Fly(movement, jump, Vector2.zero, velocity, 1f, ability.controlLockTime, 0f, step, path);
        }

        private static void Fly(MovementParams movement, JumpController jump, Vector2 start, Vector2 velocity, float moveInput, float lockTime, float endHeight, float step, List<Vector2> path)
        {
            Vector2 position = start;
            float time = 0f;

            path.Clear();
            path.Add(position);

            for (int i = 0; i < MaxSteps; i++)
            {
                if (time >= lockTime)
                {
                    velocity.x = RunController.CalculateSpeed(movement, velocity.x, moveInput, false, step);
                }

                VerticalStep verticalStep = jump.CalculateVerticalStep(movement, velocity.y, false, true, position.y, step);
                velocity.y = verticalStep.Speed;
                position += new Vector2(velocity.x * step, verticalStep.Distance);
                time += step;
                path.Add(position);

                if (position.y <= endHeight)
                {
                    break;
                }
            }
        }
    }
}
