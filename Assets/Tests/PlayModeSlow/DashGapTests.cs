using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The two gaps of the prototype room, played with the real personalities and a free runway.
    // The first gap cannot be crossed without a dash. The second one cannot be crossed without a dash in flight and the double jump together. A dash on the ground is optional.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class DashGapTests : GapCrossingFixture
    {
        private const float FirstGap = 12.5f;
        private const float SecondGap = 16.5f;

        // First gap

        [UnityTest]
        public IEnumerator TheFirstGapIsNotCrossedWithoutADash()
        {
            // The jump as each personality, with and without the switch to Child and the double jump.
            foreach (int jumper in new[] { 0, 1, 2 })
            {
                foreach (int doubleJumpStep in new[] { -1, 18, 22, 27, 32 })
                {
                    yield return AttemptFromGround(FirstGap, jumper, -1, 5, -1, -1, -1, 1, doubleJumpStep);
                    Assert.IsFalse(crossed, "Jumper " + jumper + " with a double jump at " + doubleJumpStep + " crossed the first gap.");
                }

                foreach (int switchStep in new[] { 6, 12 })
                {
                    yield return AttemptFromGround(FirstGap, jumper, -1, 5, -1, -1, switchStep, 1, switchStep + 12);
                    Assert.IsFalse(crossed, "Jumper " + jumper + " switching to Child at " + switchStep + " crossed the first gap.");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheFirstGapIsCrossedWithTheDashes()
        {
            yield return AttemptFromGround(FirstGap, 1, 6, 1, 28, 29, -1, 1, -1);
            Assert.IsTrue(crossed);
        }

        // Second gap

        [UnityTest]
        public IEnumerator TheSecondGapIsNotCrossedWithADashInFlightAndNoDoubleJump()
        {
            yield return AttemptFromGround(SecondGap, 1, 6, 1, 28, 29, -1, 1, -1);
            Assert.IsFalse(crossed, "A dash on the ground and one in flight, without the switch.");

            yield return AttemptFromGround(SecondGap, 1, 2, 1, 18, 25, 37, 1, -1);
            Assert.IsFalse(crossed, "A dash on the ground and one in flight, with the switch to Child.");
        }

        [UnityTest]
        public IEnumerator TheSecondGapIsNotCrossedWithTheDoubleJumpAndNoDashInFlight()
        {
            yield return AttemptFromGround(SecondGap, 1, 10, 1, -1, -1, -1, 1, 26);
            Assert.IsFalse(crossed, "A dash on the ground, then the jump and the double jump.");

            yield return AttemptFromGround(SecondGap, 2, 1, -1, -1, -1, 5, 1, 17);
            Assert.IsFalse(crossed, "A dash on the ground, a jump as Protector, then Child and the double jump.");
        }

        [UnityTest]
        public IEnumerator TheSecondGapIsCrossedWithOneDashInFlightAndTheDoubleJump()
        {
            yield return AttemptFromGround(SecondGap, 1, -1, 5, 24, 24, 36, 1, 42);
            Assert.IsTrue(crossed, "No dash on the ground.");
        }

        [UnityTest]
        public IEnumerator TheSecondGapIsCrossedWithADashOnTheGroundADashInFlightAndTheDoubleJump()
        {
            yield return AttemptFromGround(SecondGap, 1, 2, 1, 11, 23, 34, 1, 41);
            Assert.IsTrue(crossed);
        }
    }
}
