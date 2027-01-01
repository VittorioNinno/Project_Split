using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The two gaps of the prototype room, played with the real personalities and a free runway.
    // The first gap cannot be crossed without a dash. The second one cannot be crossed without a dash in flight and the double jump together. A dash on the ground is optional.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class DashGapTests : PersonalityTestFixture
    {
        private const float FirstGap = 12.5f;
        private const float SecondGap = 16.5f;

        private PersonalityDefinition[] personalities;
        private bool crossed;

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

        // Plan: personality of the ground jump, steps before the jump for the dash and for the switch, the step of the switch
        // to Protector, of the second dash, of the switch to the last personality, that personality and the step of the double jump.
        // Steps count from the jump and -1 means never. The first run finds where the jump happens,
        // then the gap is built to start exactly there.
        private IEnumerator AttemptFromGround(float gapWidth, int jumper, int dashBefore, int switchBefore, int toProtector, int secondDash, int switchBack, int target, int doubleJumpStep)
        {
            personalities = new[] { Load("Perfectionist"), Load("Child"), Load("Protector") };
            perfectionist = personalities[0];
            child = personalities[1];
            protector = personalities[2];

            if (player == null)
            {
                nearFloor = Box(new Vector3(0f, -1f, 0f), new Vector3(120f, 2f, 8f));
                farFloor = Box(new Vector3(200f, -1f, 0f), new Vector3(8f, 2f, 8f));
                CreatePersonalityPlayer(new Vector3(-27f, 1.4f, 0f), protector);
                yield return Settle();
            }

            nearFloor.GetComponent<BoxCollider>().size = new Vector3(120f, 2f, 8f);
            nearFloor.transform.position = new Vector3(0f, -1f, 0f);
            Physics.SyncTransforms();

            float takeoff = 0f;
            yield return RunPlan(jumper, dashBefore, switchBefore, toProtector, secondDash, switchBack, target, doubleJumpStep, value => takeoff = value, float.PositiveInfinity);

            nearFloor.GetComponent<BoxCollider>().size = new Vector3(takeoff + 60f, 2f, 8f);
            nearFloor.transform.position = new Vector3((takeoff - 60f) * 0.5f, -1f, 0f);
            farFloor.transform.position = new Vector3(takeoff + gapWidth + 4f, -1f, 0f);
            Physics.SyncTransforms();

            crossed = false;
            yield return RunPlan(jumper, dashBefore, switchBefore, toProtector, secondDash, switchBack, target, doubleJumpStep, value => { }, takeoff + gapWidth);
        }

        private GameObject nearFloor;
        private GameObject farFloor;

        private IEnumerator RunPlan(int jumper, int dashBefore, int switchBefore, int toProtector, int secondDash, int switchBack, int target, int doubleJumpStep, System.Action<float> takeoffFound, float farEdge)
        {
            Stick(0f);
            Button(false);
            AbilityButton(false);
            yield return Steps(1);
            personalityBody.TrySwitchTo(protector);
            motor.Teleport(new Vector3(-27f, protector.capsuleHeight * 0.5f + 0.03f, 0f));
            yield return StepsUntil(() => motor.IsGrounded, 30);
            yield return Steps(22);

            Stick(1f);
            for (int step = -60; step <= 200; step++)
            {
                if (dashBefore > 0 && step == -dashBefore) AbilityButton(true);
                else if (dashBefore > 0 && step == -dashBefore + 1) AbilityButton(false);
                if (jumper != 2 && step == -switchBefore) personalityBody.TrySwitchTo(personalities[jumper]);
                if (step == 0)
                {
                    takeoffFound(body.position.x);
                    Button(true);
                }

                if (toProtector != -1 && step == toProtector) personalityBody.TrySwitchTo(protector);
                if (secondDash != -1 && step == secondDash) AbilityButton(true);
                else if (secondDash != -1 && step == secondDash + 1) AbilityButton(false);
                if (switchBack != -1 && step == switchBack) personalityBody.TrySwitchTo(personalities[target]);
                if (doubleJumpStep != -1 && step == doubleJumpStep - 1) Button(false);
                if (doubleJumpStep != -1 && step == doubleJumpStep) Button(true);

                yield return Steps(1);

                if (body.position.y < -3f)
                {
                    yield break;
                }

                if (step > 1 && motor.IsGrounded && body.position.x > farEdge)
                {
                    crossed = true;
                    yield break;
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
