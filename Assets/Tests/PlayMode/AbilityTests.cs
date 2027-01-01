using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the abilities of Child: the double jump and the wall jump.
    public class AbilityTests : PersonalityTestFixture
    {
        private const float WallFace = 1.5f;

        private DoubleJumpAbility doubleJump;
        private WallJumpAbility wallJump;

        [SetUp]
        public void CreateAbilities()
        {
            doubleJump = ScriptableObject.CreateInstance<DoubleJumpAbility>();
            doubleJump.jumpHeight = 2f;
            createdAssets.Add(doubleJump);

            wallJump = ScriptableObject.CreateInstance<WallJumpAbility>();
            wallJump.pushSpeed = 6f;
            wallJump.jumpHeight = 2f;
            wallJump.controlLockTime = 0.3f;
            wallJump.coyoteTime = 0.1f;
            wallJump.slideSpeed = 2f;
            wallJump.maxWallAngle = 15f;
            wallJump.checkDistance = 0.05f;
            createdAssets.Add(wallJump);

            child.abilities = new AbilityDefinition[] { doubleJump, wallJump };
        }

        // Double jump

        [UnityTest]
        public IEnumerator DoubleJumpWorksOncePerFlight()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(20);
            Assert.Less(motor.Velocity.y, 0f, "The character should be falling.");

            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f, "The double jump should work.");

            yield return Steps(18);
            Assert.Less(motor.Velocity.y, 0f);

            yield return PressJump();
            Assert.Less(motor.Velocity.y, 0f, "A second double jump in the same flight must not work.");
        }

        [UnityTest]
        public IEnumerator DoubleJumpReachesItsOwnHeight()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(20);

            float feetBefore = FeetHeight();
            yield return PressJump();
            float peak = FeetHeight();
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            Assert.AreEqual(doubleJump.jumpHeight, peak - feetBefore, 0.2f);
        }

        [UnityTest]
        public IEnumerator DoubleJumpReplacesTheSpeedWhileFalling()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(20);
            Assert.Less(motor.Velocity.y, -3f);

            yield return PressJump();

            AssertSpeedJustAfterLaunch(doubleJump.LaunchSpeed(child.movementParams));
        }

        [UnityTest]
        public IEnumerator DoubleJumpReplacesTheSpeedWhileRising()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(3);
            Assert.Greater(motor.Velocity.y, 5f);

            yield return PressJump();

            AssertSpeedJustAfterLaunch(doubleJump.LaunchSpeed(child.movementParams));
        }

        [UnityTest]
        public IEnumerator DoubleJumpCanBeCutShortByReleasingTheButton()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(20);

            float feetBefore = FeetHeight();
            yield return PressJump();
            Button(false);

            float peak = FeetHeight();
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            float height = peak - feetBefore;
            Assert.Less(height, doubleJump.jumpHeight - 0.5f);
            Assert.GreaterOrEqual(height, child.movementParams.minJumpHeight - 0.15f);
        }

        [UnityTest]
        public IEnumerator DoubleJumpIsRestoredOnTheGround()
        {
            yield return StartOnTheGround();

            for (int flight = 0; flight < 2; flight++)
            {
                yield return PressJump();
                yield return Steps(20);
                yield return PressJump();
                Assert.Greater(motor.Velocity.y, 0f, "Double jump of flight " + flight);

                Button(false);
                yield return WaitUntilGrounded();
            }
        }

        [UnityTest]
        public IEnumerator DoubleJumpIsAvailableAfterWalkingOffALedge()
        {
            Box(new Vector3(-15f, -1f, 0f), new Vector3(30f, 2f, 8f));
            CreatePersonalityPlayer(new Vector3(-5f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return Steps(60);
            Assert.IsFalse(motor.IsGrounded);
            Stick(0f);
            yield return Steps(15);

            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f);
        }

        [UnityTest]
        public IEnumerator WallJumpDoesNotRestoreTheDoubleJump()
        {
            Floor();
            LeftWall();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(0f, 6f);
            yield return Steps(2);
            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f);
            yield return Steps(32);
            Assert.Less(motor.Velocity.y, 0f);

            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f, "The wall jump should happen.");

            yield return Steps(32);
            Assert.Less(motor.Velocity.y, 0f);
            yield return PressJump();
            Assert.Less(motor.Velocity.y, 0f, "The double jump was already spent.");
        }

        [UnityTest]
        public IEnumerator ChangingPersonalityDoesNotRestoreTheDoubleJump()
        {
            yield return StartOnTheGround();

            yield return PressJump();
            yield return Steps(20);
            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f);
            yield return Steps(18);

            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            yield return Steps(2);
            Assert.Less(motor.Velocity.y, 0f);

            yield return PressJump();
            Assert.Less(motor.Velocity.y, 0f, "Changing personality must not restore the double jump.");
        }

        [UnityTest]
        public IEnumerator ChildBecomingChildInTheAirHasTheDoubleJump()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            yield return PressJump();
            yield return Steps(18);
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            yield return Steps(4);

            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f);
        }

        [UnityTest]
        public IEnumerator PressJustBeforeLandingKeepsTheDoubleJumpForTheGroundJump()
        {
            yield return StartOnTheGround();

            motor.Teleport(new Vector3(0f, 0.4f + 0.6f + 0.03f, 0f));
            yield return PressJump();

            float peak = 0f;
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            Assert.AreEqual(child.movementParams.jumpHeight, peak, 0.2f, "It should be the full jump from the ground.");

            yield return Steps(0);
            Button(false);
            yield return WaitUntilGrounded();
            yield return PressJump();
            yield return Steps(20);
            yield return PressJump();
            Assert.Greater(motor.Velocity.y, 0f, "The double jump must still be available after the next jump.");
        }

        [UnityTest]
        public IEnumerator PressWellAboveTheGroundSpendsTheDoubleJump()
        {
            yield return StartOnTheGround();

            motor.Teleport(new Vector3(0f, 3f, 0f));
            yield return PressJump();

            Assert.Greater(motor.Velocity.y, 0f);
            Assert.IsTrue(personalityBody.GetComponent<CharacterAbilities>().DoubleJump.IsSpent);
        }

        // Wall jump

        [UnityTest]
        public IEnumerator WallJumpPushesAwayFromTheWallWithItsOwnHeight()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();

            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);
            AssertSpeedJustAfterLaunch(wallJump.LaunchSpeed(child.movementParams));
        }

        [UnityTest]
        public IEnumerator WallJumpCanBeCutShortByReleasingTheButton()
        {
            yield return StartAtTheLeftWall();

            float feetBefore = FeetHeight();
            yield return PressJump();
            Button(false);

            float peak = FeetHeight();
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            float height = peak - feetBefore;
            Assert.Less(height, wallJump.jumpHeight - 0.5f);
            Assert.GreaterOrEqual(height, child.movementParams.minJumpHeight - 0.15f);
        }

        [UnityTest]
        public IEnumerator WallJumpOnTheRightWallPushesLeft()
        {
            Floor();
            RightWall();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(WallFace - 0.35f - 0.03f, 12f);
            yield return Steps(2);
            yield return PressJump();

            Assert.AreEqual(-wallJump.pushSpeed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator HorizontalControlIsIgnoredForTheLockTime()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();
            Stick(-1f);
            yield return Steps(10);
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f, "The control must still be locked.");

            yield return Steps(25);
            Assert.Less(motor.Velocity.x, wallJump.pushSpeed - 1f, "The control must work again after the lock.");
        }

        [UnityTest]
        public IEnumerator SlideLimitsTheFallWhenPressingTowardTheWall()
        {
            yield return StartAtTheLeftWall();

            Stick(-1f);
            yield return Steps(30);

            Assert.AreEqual(-wallJump.slideSpeed, motor.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator NoSlideWhenNotPressingTowardTheWall()
        {
            yield return StartAtTheLeftWall();

            Stick(0f);
            yield return Steps(30);
            Assert.Less(motor.Velocity.y, -wallJump.slideSpeed - 2f);
        }

        [UnityTest]
        public IEnumerator NoSlideWhenPressingAwayFromTheWall()
        {
            yield return StartAtTheLeftWall();

            Stick(1f);
            yield return Steps(30);
            Assert.Less(motor.Velocity.y, -wallJump.slideSpeed - 2f);
        }

        [UnityTest]
        public IEnumerator SlideDoesNotSlowTheRise()
        {
            Floor();
            LeftWall();
            CreatePersonalityPlayer(new Vector3(-WallFace + 0.35f + 0.03f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Stick(-1f);
            yield return PressJump();
            yield return Steps(3);
            Assert.Greater(motor.Velocity.y, 5f);

            float peak = 0f;
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            Assert.AreEqual(child.movementParams.jumpHeight, peak, 0.2f);
        }

        [UnityTest]
        public IEnumerator NoSlideOnTheGround()
        {
            Floor();
            LeftWall();
            CreatePersonalityPlayer(new Vector3(-WallFace + 0.35f + 0.03f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Stick(-1f);
            yield return Steps(10);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(0f, motor.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator WallJumpIsNotRepeatedOnTheSameSide()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);

            yield return GoBackToTheLeftWall();
            yield return PressJump();

            Assert.AreEqual(0f, motor.Velocity.x, 0.01f, "The same side must not allow a second wall jump.");
        }

        [UnityTest]
        public IEnumerator TouchingTheOppositeWallAllowsTheFirstSideAgain()
        {
            Floor();
            LeftWall();
            RightWall();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);

            Place(WallFace - 0.35f - 0.03f, 12f);
            yield return Steps(3);

            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f, "The first side should work again.");
        }

        [UnityTest]
        public IEnumerator LandingAllowsTheSameSideAgain()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();
            Button(false);
            Stick(0f);
            yield return WaitUntilGrounded();

            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
            yield return PressJump();

            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheSameSideMeansTheSideAndNotTheCollider()
        {
            Floor();
            Box(new Vector3(-WallFace - 0.5f, 5f, 0f), new Vector3(1f, 10f, 8f));
            Box(new Vector3(-WallFace - 0.5f, 25f, 0f), new Vector3(1f, 10f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(-WallFace + 0.35f + 0.03f, 6f);
            yield return Steps(2);
            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);

            Place(-WallFace + 0.35f + 0.03f, 24f);
            yield return Steps(2);
            yield return PressJump();

            Assert.AreEqual(0f, motor.Velocity.x, 0.01f, "Another collider on the same side must not allow a jump.");
        }

        [UnityTest]
        public IEnumerator WallJumpIsAllowedBrieflyAfterLeavingTheWall([Values(3, 8)] int stepsAway)
        {
            yield return StartAtTheLeftWall();

            Place(-WallFace + 0.35f + 1.5f, 12f);
            yield return Steps(stepsAway);
            yield return PressJump();

            bool jumped = Mathf.Approximately(motor.Velocity.x, wallJump.pushSpeed);
            Assert.AreEqual(stepsAway * PhysicsStep < wallJump.coyoteTime, jumped);
        }

        [UnityTest]
        public IEnumerator WallJumpTakesPriorityOverTheDoubleJump()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);

            yield return Steps(10);
            Button(false);
            float before = motor.Velocity.y;
            yield return PressJump();
            Assert.Greater(motor.Velocity.y, before + 5f, "The double jump should still be available.");
        }

        [UnityTest]
        public IEnumerator ChangingPersonalityKeepsTheLockAndTheLastWallSide()
        {
            yield return StartAtTheLeftWall();

            yield return PressJump();
            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));

            Stick(-1f);
            yield return Steps(8);
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f, "The lock must survive the change.");

            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Stick(0f);
            yield return GoBackToTheLeftWall();
            yield return PressJump();

            Assert.AreEqual(0f, motor.Velocity.x, 0.01f, "The last wall side must survive the change.");
        }

        [UnityTest]
        public IEnumerator OnlyNearlyVerticalWallsCount([Values(0f, 10f, -10f, 20f, -20f, 45f, 60f)] float tilt)
        {
            Floor();
            Box(new Vector3(-WallFace - 0.5f, 25f, 0f), new Vector3(1f, 60f, 8f), tilt);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            PlaceAgainstTheLeftWall(25f);
            yield return Steps(2);
            yield return PressJump();

            bool jumped = Mathf.Approximately(motor.Velocity.x, wallJump.pushSpeed);
            Assert.AreEqual(Mathf.Abs(tilt) <= wallJump.maxWallAngle, jumped, "Tilt " + tilt);
        }

        [UnityTest]
        public IEnumerator ACeilingIsNotAWall()
        {
            Floor();
            Box(new Vector3(0f, 20f, 0f), new Vector3(30f, 1f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(0f, 18f);
            yield return Steps(3);
            yield return PressJump();

            // Only the double jump can answer: the horizontal speed stays untouched.
            Assert.AreEqual(0f, motor.Velocity.x, 0.01f);
        }

        // Landing and rebounds

        [UnityTest]
        public IEnumerator LandingRestoresTheAbilitiesInTheSameStep([Values(50f, 60f, 30f, 15f)] float framesPerSecond)
        {
            yield return StartAtTheLeftWall();
            SetFramesPerSecond(framesPerSecond);
            CharacterAbilities abilities = player.GetComponent<CharacterAbilities>();

            yield return PressJumpUntil(() => abilities.WallJump.LastJumpSide == -1);
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);
            yield return Wait(0.2f);
            yield return PressJumpUntil(() => abilities.DoubleJump.IsSpent);
            Assert.IsTrue(abilities.DoubleJump.IsSpent);
            Assert.AreEqual(-1, abilities.WallJump.LastJumpSide);

            Button(false);
            yield return WaitUntilGrounded();

            Assert.IsFalse(abilities.DoubleJump.IsSpent, "The double jump must be restored by the landing step.");
            Assert.AreEqual(0, abilities.WallJump.LastJumpSide, "The wall side must be restored by the landing step.");
        }

        [UnityTest]
        public IEnumerator ManyReboundsRestoreTheDoubleJumpAndTheWallSide(
            [Values(60f, 30f, 15f)] float framesPerSecond,
            [Values(true, false)] bool pressBeforeLanding)
        {
            Floor();
            LeftWall();
            CreatePersonalityPlayer(new Vector3(-WallFace + 0.35f + 0.03f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();
            SetFramesPerSecond(framesPerSecond);

            CharacterAbilities abilities = player.GetComponent<CharacterAbilities>();
            Stick(-1f);
            yield return PressJumpUntil(() => !motor.IsGrounded);
            Assert.Greater(motor.Velocity.y, 0f);

            for (int bounce = 0; bounce < 8; bounce++)
            {
                string label = "Bounce " + bounce;
                Assert.IsFalse(abilities.DoubleJump.IsSpent, label + ": double jump not restored.");
                Assert.AreEqual(0, abilities.WallJump.LastJumpSide, label + ": wall side not restored.");

                // Back next to the wall, then a wall jump on the same side as in every other bounce.
                Button(false);
                yield return Steps(1);
                motor.Reposition(new Vector3(-WallFace + 0.35f + 0.03f, body.position.y, 0f));
                Button(true);
                yield return StepsUntil(() => abilities.WallJump.LastJumpSide == -1);
                Assert.AreEqual(-1, abilities.WallJump.LastJumpSide, label + ": the wall jump did not happen.");
                Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f, label);

                yield return Wait(0.2f);
                float speedBefore = motor.Velocity.y;
                yield return PressJumpUntil(() => abilities.DoubleJump.IsSpent);
                Assert.IsTrue(abilities.DoubleJump.IsSpent, label + ": double jump not used.");
                Assert.Greater(motor.Velocity.y, speedBefore, label + ": double jump did not launch.");

                // Fall, and press jump just before landing or on the first step on the ground.
                Button(false);
                yield return WaitUntilFalling();
                yield return PressJumpForTheNextLanding(pressBeforeLanding);
                Assert.Greater(motor.Velocity.y, 0f, label + ": no rebound.");
            }
        }

        // Helpers

        private IEnumerator StartOnTheGround()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();
        }

        private IEnumerator StartAtTheLeftWall()
        {
            Floor();
            LeftWall();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
        }

        private IEnumerator GoBackToTheLeftWall()
        {
            Button(false);
            Place(-WallFace + 0.35f + 0.03f, 12f);
            yield return Steps(2);
        }

        private void LeftWall()
        {
            Box(new Vector3(-WallFace - 0.5f, 30f, 0f), new Vector3(1f, 60f, 8f));
        }

        private void RightWall()
        {
            Box(new Vector3(WallFace + 0.5f, 30f, 0f), new Vector3(1f, 60f, 8f));
        }

        // Puts the character in the air, next to the left wall, whatever the tilt of the wall.
        private void PlaceAgainstTheLeftWall(float feetHeight)
        {
            var capsule = player.GetComponent<CapsuleCollider>();
            Place(0f, feetHeight);

            CapsuleCaster.GetCapsulePoints(capsule, player.transform.position, out Vector3 bottom, out Vector3 top, out float radius);
            Assert.IsTrue(Physics.CapsuleCast(bottom, top, radius, Vector3.left, out RaycastHit hit, 10f), "The wall was not found.");

            Place(-(hit.distance - 0.03f), feetHeight);
        }

        // Puts the feet of the character at a position, in the air and without speed.
        private void Place(float x, float feetHeight)
        {
            var capsule = player.GetComponent<CapsuleCollider>();
            motor.Teleport(new Vector3(x, feetHeight + capsule.height * 0.5f + 0.03f, 0f));
        }

        // Releases and presses the jump button, so that the game sees a new press.
        private IEnumerator PressJump()
        {
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return Steps(1);
        }

        // Releases and presses the jump button, then waits until the game reacted. At a low frame rate
        // the press can be read a frame later than at 50 frames per second.
        private IEnumerator PressJumpUntil(System.Func<bool> reacted)
        {
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return StepsUntil(reacted);
        }

        private IEnumerator StepsUntil(System.Func<bool> condition)
        {
            for (int frame = 0; frame < 8; frame++)
            {
                yield return new WaitForFixedUpdate();

                if (condition())
                {
                    yield break;
                }
            }
        }

        private IEnumerator Wait(float seconds)
        {
            return Steps(Mathf.CeilToInt(seconds / Time.captureDeltaTime));
        }

        private IEnumerator WaitUntilFalling()
        {
            for (int frame = 0; frame < 600 && !(motor.Velocity.y < 0f && !motor.IsGrounded); frame++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        // Presses jump close to the ground or on the first grounded step, and waits for the rebound.
        private IEnumerator PressJumpForTheNextLanding(bool beforeLanding)
        {
            bool pressed = false;

            for (int frame = 0; frame < 300; frame++)
            {
                bool time = beforeLanding ? FeetHeight() < 0.8f : motor.IsGrounded;
                if (!pressed && time)
                {
                    Button(true);
                    pressed = true;
                }

                yield return new WaitForFixedUpdate();

                if (pressed && !motor.IsGrounded && motor.Velocity.y > 0f)
                {
                    yield break;
                }
            }
        }

        private IEnumerator WaitUntilGrounded()
        {
            for (int step = 0; step < 300 && !motor.IsGrounded; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(motor.IsGrounded);
        }

        // Right after a launch, the speed is the launch speed lowered by one step of gravity.
        private void AssertSpeedJustAfterLaunch(float launchSpeed)
        {
            float expected = launchSpeed - child.movementParams.Gravity * PhysicsStep;
            Assert.AreEqual(expected, motor.Velocity.y, 0.05f);
        }
    }
}
