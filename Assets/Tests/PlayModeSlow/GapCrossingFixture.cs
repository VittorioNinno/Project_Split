using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Tests
{
    // Runs scripted jumps from a free runway to a gap of any width, with the real personalities.
    // A plan gives the personality of the jump and the steps of the dashes, the switches and the double jump.
    public abstract class GapCrossingFixture : PersonalityTestFixture
    {
        protected PersonalityDefinition[] personalities;
        protected bool crossed;

        // How far below the near floor the far side is.
        protected float farDrop;

        // How far from the take-off point the feet come back to the height of the floor, when there is no far side.
        protected float reach;

        // Plan: personality of the ground jump, steps before the jump for the dash and for the switch, the step of the switch
        // to Protector, of the second dash, of the switch to the last personality, that personality and the step of the double jump.
        // Steps count from the jump and -1 means never. The first run finds where the jump happens,
        // then the gap is built to start exactly there.
        protected IEnumerator AttemptFromGround(float gapWidth, int jumper, int dashBefore, int switchBefore, int toProtector, int secondDash, int switchBack, int target, int doubleJumpStep)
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
            farFloor.transform.position = new Vector3(float.IsInfinity(gapWidth) ? 10000f : takeoff + gapWidth + 4f, -1f - farDrop, 0f);
            Physics.SyncTransforms();

            crossed = false;
            reach = 0f;
            yield return RunPlan(jumper, dashBefore, switchBefore, toProtector, secondDash, switchBack, target, doubleJumpStep, value => { }, takeoff + gapWidth);
        }

        private GameObject nearFloor;
        private GameObject farFloor;

        protected IEnumerator RunPlan(int jumper, int dashBefore, int switchBefore, int toProtector, int secondDash, int switchBack, int target, int doubleJumpStep, System.Action<float> takeoffFound, float farEdge)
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
            float takeoffX = 0f;
            for (int step = -60; step <= 200; step++)
            {
                if (dashBefore > 0 && step == -dashBefore) AbilityButton(true);
                else if (dashBefore > 0 && step == -dashBefore + 1) AbilityButton(false);
                if (jumper != 2 && step == -switchBefore) personalityBody.TrySwitchTo(personalities[jumper]);
                if (step == 0)
                {
                    takeoffX = body.position.x;
                    takeoffFound(takeoffX);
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

                // Without a far side, the reach is where the feet come back down to the height of the floor.
                if (float.IsPositiveInfinity(farEdge) && step > 1 && !motor.IsGrounded && motor.Velocity.y < 0f && FeetHeight() <= 0f)
                {
                    reach = body.position.x - takeoffX;
                    yield break;
                }
            }
        }

        protected static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }

        protected IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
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
