using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The limits that the bridge gap and the stair height of the prototype room rely on, measured with the current values.
    // If a value of a personality changes, these tests fail and the room must be checked again.
    // Run them before a commit with the Slow category.
    [Category("Slow")]
    public class BridgeAndStairReachTests : GapCrossingFixture
    {
        // The best known ground sequences (jumper, dash before, switch before, to Protector, second dash, switch back, target, double jump).
        private static readonly int[][] BestCrossings =
        {
            new[] { 1, 5, 1, 22, 30, 41, 1, 49 },
            new[] { 1, 2, 1, 19, 23, 34, 1, 41 },
            new[] { 1, 6, 1, 24, 25, 46, 1, 42 },
            new[] { 1, -1, 5, 24, 24, 36, 1, 42 },
        };

        // The bridge gap of the room is at least this much above the longest distance measured here.
        private const float LongestJumpLimit = 22.6f;

        // The ledge of the stair is at least this much above the highest climb measured here.
        private const float HighestClimbLimit = 7.9f;

        [UnityTest, Timeout(1200000)]
        public IEnumerator NoKnownSequenceJumpsFartherThanTheLimitOfTheBridgeGap()
        {
            float longest = 0f;
            foreach (int[] plan in BestCrossings)
            {
                yield return AttemptFromGround(float.PositiveInfinity, plan[0], plan[1], plan[2], plan[3], plan[4], plan[5], plan[6], plan[7]);
                longest = Mathf.Max(longest, reach);
            }

            Assert.Greater(longest, 20f, "the measurement must have found a real crossing");
            Assert.LessOrEqual(longest, LongestJumpLimit);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AWallJumpFollowedByADoubleJumpClimbsLessThanTheLimitOfTheStair()
        {
            personalities = new[] { Load("Perfectionist"), Load("Child"), Load("Protector") };
            perfectionist = personalities[0];
            child = personalities[1];
            protector = personalities[2];

            Box(new Vector3(0f, -1f, 0f), new Vector3(200f, 2f, 8f));
            Box(new Vector3(5.5f, 20f, 0f), new Vector3(10f, 40f, 8f));
            CreatePersonalityPlayer(new Vector3(-20f, 1.2f, 0f), child);
            yield return Settle();

            float highest = 0f;
            for (int wallStep = 2; wallStep <= 40; wallStep += 3)
            {
                for (int doubleStep = -1; doubleStep <= 80; doubleStep += 5)
                {
                    yield return Climb(wallStep, doubleStep);
                    highest = Mathf.Max(highest, reach);
                }
            }

            Assert.Greater(highest, 6f, "the measurement must have found a real climb");
            Assert.LessOrEqual(highest, HighestClimbLimit);
        }

        // Height reached next to a wall on the right: a jump, a wall jump at one step and a double jump at another.
        private IEnumerator Climb(int wallStep, int doubleStep)
        {
            Stick(0f);
            Button(false);
            yield return Steps(1);
            personalityBody.TrySwitchTo(child);
            motor.Teleport(new Vector3(-child.capsuleRadius - 0.05f, child.capsuleHeight * 0.5f + 0.03f, 0f));
            yield return Steps(12);

            Stick(1f);
            float highest = 0f;
            for (int step = 0; step < 150; step++)
            {
                if (step == 0)
                {
                    Button(true);
                }

                if (step == wallStep - 1 || step == doubleStep - 1)
                {
                    Button(false);
                }

                if (step == wallStep || step == doubleStep)
                {
                    Button(true);
                }

                yield return Steps(1);
                highest = Mathf.Max(highest, FeetHeight());

                if (step > 5 && motor.IsGrounded)
                {
                    break;
                }
            }

            Button(false);
            reach = highest;
        }
    }
}
