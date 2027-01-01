using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The gap of the fast platforms of the prototype room, played with the real personalities and a free runway:
    // the best known sequences of jumps, dashes and switches never reach the far platform, which is below the ledge.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class FastPlatformGapTests : GapCrossingFixture
    {
        // Distance from the edge of the ledge to the edge of the far platform, and how far the far platform is below the ledge.
        private const float Gap = 29f;
        private const float Drop = 7f;

        // The best known ground sequences (jumper, dash before, switch before, to Protector, second dash, switch back, target, double jump).
        private static readonly int[][] BestCrossings =
        {
            new[] { 1, 5, 1, 22, 30, 41, 1, 49 },
            new[] { 1, 2, 1, 19, 23, 34, 1, 41 },
            new[] { 1, 6, 1, 24, 25, 46, 1, 42 },
            new[] { 1, -1, 5, 24, 24, 36, 1, 42 },
        };

        [UnityTest, Timeout(1200000)]
        public IEnumerator NoKnownSequenceCrossesTheGapOfTheFastPlatformsToTheFarPlatform()
        {
            farDrop = Drop;

            foreach (int[] plan in BestCrossings)
            {
                yield return AttemptFromGround(Gap, plan[0], plan[1], plan[2], plan[3], plan[4], plan[5], plan[6], plan[7]);
                Assert.IsFalse(crossed, "The sequence " + string.Join(",", plan) + " crossed the gap of the fast platforms.");
            }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheGapIsWiderThanTheLongestMeasuredJumpByAMargin()
        {
            farDrop = Drop;
            float longest = 0f;

            foreach (int[] plan in BestCrossings)
            {
                yield return AttemptFromGround(float.PositiveInfinity, plan[0], plan[1], plan[2], plan[3], plan[4], plan[5], plan[6], plan[7]);
                longest = Mathf.Max(longest, reach);
            }

            Assert.Greater(Gap, longest + 3f, "The gap must be clearly wider than the longest jump on flat ground.");
        }
    }
}
