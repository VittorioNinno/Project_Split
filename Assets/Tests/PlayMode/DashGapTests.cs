using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The dash gap of the prototype room, played with the real personalities.
    // The gap is crossed only by a Protector dash, a switch to Child and a jump.
    public class DashGapTests : PersonalityTestFixture
    {
        private const float RunwayLength = 1.5f;
        private const float GapWidth = 14.6f;
        private const float PlatformLength = 8f;

        private PersonalityDefinition[] personalities;

        [UnityTest]
        public IEnumerator DashSwitchToChildAndJumpCrossTheGap()
        {
            yield return Attempt(2, -1, 13, 24, 1, 28);
            Assert.IsTrue(crossed, "The full sequence must cross the gap.");
        }

        [UnityTest]
        public IEnumerator ADashAndASwitchWithoutTheDoubleJumpDoNotCross()
        {
            yield return Attempt(1, 30, 30, 42, 0, -1);
            Assert.IsFalse(crossed);
        }

        [UnityTest]
        public IEnumerator TheDashOfProtectorAloneDoesNotCross()
        {
            yield return Attempt(2, -1, 18, -1, 0, -1);
            Assert.IsFalse(crossed);
        }

        [UnityTest]
        public IEnumerator ChildWithoutTheDashDoesNotCross()
        {
            yield return Attempt(1, -1, -1, -1, 0, 27);
            Assert.IsFalse(crossed);
        }

        private bool crossed;

        // Start index, step of the switch to Protector, step of the dash, step of the switch back,
        // the personality switched to (0 Perfectionist, 1 Child) and the step of the double jump. -1 means never.
        private IEnumerator Attempt(int start, int switchToProtector, int dashStep, int switchBack, int target, int doubleJumpStep)
        {
            personalities = new[] { Load("Perfectionist"), Load("Child"), Load("Protector") };
            perfectionist = personalities[0];
            child = personalities[1];
            protector = personalities[2];

            float runwayStart = -10f;
            float gapStart = runwayStart + RunwayLength;
            Box(new Vector3(runwayStart + RunwayLength * 0.5f - 0.5f, -1f, 0f), new Vector3(RunwayLength + 1f, 2f, 8f));
            Box(new Vector3(gapStart + GapWidth + PlatformLength * 0.5f, -1f, 0f), new Vector3(PlatformLength, 2f, 8f));

            CreatePersonalityPlayer(new Vector3(runwayStart, 1.4f, 0f), personalities[start]);
            yield return Settle();

            float landingEdge = gapStart + GapWidth;
            crossed = false;
            Stick(1f);
            yield return StepsUntil(() => body.position.x >= gapStart, 200);

            Button(true);
            for (int step = 1; step <= 150; step++)
            {
                if (step == switchToProtector) personalityBody.TrySwitchTo(protector);
                if (step == dashStep) Dash(true);
                else if (dashStep != -1 && step == dashStep + 1) Dash(false);
                if (step == switchBack) personalityBody.TrySwitchTo(personalities[target]);
                if (doubleJumpStep != -1 && step == doubleJumpStep - 1) Button(false);
                if (doubleJumpStep != -1 && step == doubleJumpStep) Button(true);

                yield return Steps(1);

                if (body.position.y < -3f)
                {
                    break;
                }

                if (motor.IsGrounded && body.position.x > landingEdge)
                {
                    crossed = true;
                    break;
                }
            }
        }

        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }

        private IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames; frame++)
            {
                yield return new WaitForFixedUpdate();

                if (condition())
                {
                    yield break;
                }
            }
        }
    }
}
