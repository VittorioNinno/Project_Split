using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the character motor. A virtual gamepad drives the real input path.
    public class CharacterMotorTests : CharacterTestFixture
    {
        // Standing and running

        [UnityTest]
        public IEnumerator StandsOnTheGroundAtRest()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(RestHeight, body.position.y, 0.01f);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AcceleratesAndDeceleratesOnTheGround()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(200f, 2f, 8f));
            CreatePlayer(new Vector3(-90f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            float previous = 0f;
            int accelerationSteps = 0;
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = motor.Velocity.x;
                if (previous > 0f && speed < parameters.maxRunSpeed)
                {
                    Assert.AreEqual(parameters.groundAcceleration * PhysicsStep, speed - previous, 1e-3f);
                    accelerationSteps++;
                }

                previous = speed;
            }

            Assert.AreEqual(parameters.maxRunSpeed, motor.Velocity.x, 1e-3f);
            Assert.GreaterOrEqual(accelerationSteps, 8);

            Stick(0f);
            int decelerationSteps = 0;
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = motor.Velocity.x;
                if (previous < parameters.maxRunSpeed && speed > 0f && previous > 0f)
                {
                    Assert.AreEqual(parameters.groundDeceleration * PhysicsStep, previous - speed, 1e-3f);
                    decelerationSteps++;
                }

                previous = speed;
            }

            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);
            Assert.GreaterOrEqual(decelerationSteps, 3);
        }

        [UnityTest]
        public IEnumerator AirControlUsesTheAirRates()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 60f, 0f));
            yield return new WaitForFixedUpdate();

            Stick(1f);
            float previous = 0f;
            int accelerationSteps = 0;
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = motor.Velocity.x;
                if (previous > 0f)
                {
                    Assert.AreEqual(parameters.airAcceleration * PhysicsStep, speed - previous, 1e-3f);
                    accelerationSteps++;
                }

                previous = speed;
            }

            Assert.IsFalse(motor.IsGrounded);
            Assert.GreaterOrEqual(accelerationSteps, 6);

            Stick(0f);
            int decelerationSteps = 0;
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = motor.Velocity.x;
                if (speed < previous && speed > 0f && previous > 0f)
                {
                    Assert.AreEqual(parameters.airDeceleration * PhysicsStep, previous - speed, 1e-3f);
                    decelerationSteps++;
                }

                previous = speed;
            }

            Assert.IsFalse(motor.IsGrounded);
            Assert.GreaterOrEqual(decelerationSteps, 4);
        }

        [UnityTest]
        public IEnumerator ParameterChangesApplyDuringPlay()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-190f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            yield return Steps(30);
            Assert.AreEqual(8f, motor.Velocity.x, 1e-3f);

            parameters.maxRunSpeed = 4f;
            yield return Steps(20);
            Assert.AreEqual(4f, motor.Velocity.x, 1e-3f);
        }

        // Jumping

        [UnityTest]
        public IEnumerator FullJumpReachesTheConfiguredHeight()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            float apex = start;
            Button(true);
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);
            }

            Assert.AreEqual(parameters.jumpHeight, apex - start, 0.03f);
        }

        [UnityTest]
        public IEnumerator PredictedJumpMatchesTheRealJump()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-150f, 1.05f, 0f));
            yield return Settle();

            // Reach top speed first, because the prediction starts at top speed.
            Stick(1f);
            yield return Steps(30);

            float restHeight = body.position.y;
            float apex = restHeight;
            float previousX = body.position.x;
            float takeOffX = 0f;
            float landingX = 0f;
            bool airborne = false;

            Button(true);
            for (int i = 0; i < 100; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);

                if (!airborne && !motor.IsGrounded)
                {
                    airborne = true;
                    takeOffX = previousX;
                }
                else if (airborne && motor.IsGrounded)
                {
                    landingX = body.position.x;
                    break;
                }

                previousX = body.position.x;
            }

            JumpPrediction prediction = parameters.FullJump;
            float oneStepOfTravel = parameters.maxRunSpeed * PhysicsStep;

            Assert.IsTrue(airborne, "The character never left the ground.");
            Assert.AreEqual(prediction.Height, apex - restHeight, 0.03f);
            Assert.AreEqual(prediction.Distance, landingX - takeOffX, oneStepOfTravel * 2f);
        }

        [UnityTest]
        public IEnumerator JumpsFromTheGroundWithoutCoyoteTimeOrJumpBuffer()
        {
            parameters.coyoteTime = 0f;
            parameters.jumpBufferTime = 0f;

            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            float apex = start;
            Button(true);
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);
            }

            Assert.AreEqual(parameters.jumpHeight, apex - start, 0.03f);
        }

        [UnityTest]
        public IEnumerator QuickTapReachesTheMinimumHeight([Values(1)] int heldFrames)
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            float apex = start;
            Button(true);
            for (int i = 0; i < heldFrames; i++)
            {
                yield return null;
            }

            Button(false);
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);
            }

            Assert.AreEqual(parameters.minJumpHeight, apex - start, 0.03f);
        }

        [UnityTest]
        public IEnumerator ReleasingCutsTheUpwardSpeedOnceAndGravityStaysTheSame()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            Button(true);
            yield return Steps(12);
            float beforeRelease = motor.Velocity.y;
            Assert.Greater(beforeRelease, 3f);

            Button(false);
            yield return Steps(1);
            float cut = motor.Velocity.y;
            Assert.AreEqual(beforeRelease * parameters.jumpCutMultiplier, cut + parameters.Gravity * PhysicsStep, 0.25f, "The speed must be cut once.");

            float previous = cut;
            for (int step = 0; step < 3; step++)
            {
                yield return Steps(1);
                Assert.AreEqual(-parameters.Gravity * PhysicsStep, motor.Velocity.y - previous, 1e-3f, "After the cut the normal rising gravity acts.");
                previous = motor.Velocity.y;
            }
        }

        [UnityTest]
        public IEnumerator TheShortestTapStillDrawsAFullArc([Values(1, 2, 3)] int heldFrames)
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            float apex = start;
            Button(true);
            for (int i = 0; i < heldFrames; i++)
            {
                yield return null;
            }

            Button(false);
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);
            }

            Assert.GreaterOrEqual(apex - start, parameters.minJumpHeight - 0.03f);
            Assert.Less(apex - start, parameters.jumpHeight);
        }

        [UnityTest]
        public IEnumerator HoldingLongerAlwaysGivesAHigherJumpWithoutSteps([Values(50f, 60f, 30f, 15f)] float framesPerSecond)
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            // At 50 frames per second every frame is one physics step and the height never goes down by more than a step.
            // At other rates the frames and the physics steps do not line up, so the height can move by a step of the rise
            // between neighbouring holds: holds two frames apart are compared, with a tolerance of one step.
            bool aligned = Mathf.Approximately(framesPerSecond, 50f);
            float tolerance = aligned ? 0.04f : parameters.JumpVelocity * PhysicsStep * 1.2f;
            int lag = aligned ? 1 : 2;
            var heights = new System.Collections.Generic.List<float> { parameters.minJumpHeight };
            float jitter = parameters.JumpVelocity * PhysicsStep * 1.5f;
            float biggestStep = 0.84f * parameters.JumpVelocity * (PhysicsStep + 1f / framesPerSecond) + jitter;
            for (int heldFrames = 1; heldFrames <= Mathf.CeilToInt(framesPerSecond * 0.6f); heldFrames++)
            {
                motor.Teleport(new Vector3(0f, 1.05f, 0f));
                Button(false);
                yield return StepsUntil(() => motor.IsGrounded, 100);
                yield return Steps(3);

                float start = body.position.y;
                float apex = start;
                Button(true);
                for (int frame = 0; frame < heldFrames; frame++)
                {
                    yield return null;
                    apex = Mathf.Max(apex, body.position.y);
                }

                Button(false);
                for (int i = 0; i < 80; i++)
                {
                    yield return new WaitForFixedUpdate();
                    apex = Mathf.Max(apex, body.position.y);
                }

                float height = apex - start;
                int count = heights.Count;
                Assert.GreaterOrEqual(height, heights[Mathf.Max(count - lag, 0)] - tolerance, "Held " + heldFrames + " frames: the jump got lower.");
                Assert.LessOrEqual(height - heights[count - 1], biggestStep, "Held " + heldFrames + " frames: the height jumped.");
                heights.Add(height);
            }

            Assert.AreEqual(parameters.jumpHeight, heights[heights.Count - 1], 0.1f, "A long hold must give the full jump.");
        }

        [UnityTest]
        public IEnumerator FallingGravityIsTheSameForShortAndLongJumps()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float shortFall = 0f;
            float longFall = 0f;
            foreach (bool tap in new[] { true, false })
            {
                motor.Teleport(new Vector3(0f, 1.05f, 0f));
                Button(false);
                yield return StepsUntil(() => motor.IsGrounded, 100);
                yield return Steps(3);

                Button(true);
                if (tap)
                {
                    yield return null;
                    yield return null;
                }
                else
                {
                    yield return Steps(19);
                }

                Button(false);
                yield return StepsUntil(() => motor.Velocity.y < -1f, 100);

                float before = motor.Velocity.y;
                yield return Steps(1);
                float fall = before - motor.Velocity.y;
                if (tap) shortFall = fall; else longFall = fall;
            }

            Assert.AreEqual(parameters.Gravity * parameters.fallGravityMultiplier * PhysicsStep, shortFall, 1e-3f);
            Assert.AreEqual(shortFall, longFall, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ReleasingMidJumpGivesAnIntermediateHeight()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            float apex = start;
            Button(true);
            yield return Steps(8);
            Button(false);
            for (int i = 0; i < 70; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, body.position.y);
            }

            float height = apex - start;
            Assert.Greater(height, parameters.minJumpHeight + 0.05f);
            Assert.Less(height, parameters.jumpHeight - 0.05f);
        }

        [UnityTest]
        public IEnumerator FallingIsFasterThanRising()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float start = body.position.y;
            Button(true);

            int risingSteps = 0;
            int fallingSteps = 0;
            bool descending = false;
            float previousHeight = start;

            for (int i = 0; i < 100; i++)
            {
                yield return new WaitForFixedUpdate();
                float height = body.position.y;

                if (!descending && height < previousHeight - 1e-4f)
                {
                    descending = true;
                }

                if (!descending && height > start + 0.01f)
                {
                    risingSteps++;
                }
                else if (descending && !motor.IsGrounded)
                {
                    fallingSteps++;
                }
                else if (descending)
                {
                    break;
                }

                previousHeight = height;
            }

            float ratio = fallingSteps / (float)risingSteps;
            float expected = 1f / Mathf.Sqrt(parameters.fallGravityMultiplier);
            Assert.AreEqual(expected, ratio, 0.1f);
        }

        [UnityTest]
        public IEnumerator FallSpeedIsClamped()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 80f, 0f));

            float lowest = 0f;
            for (int i = 0; i < 80; i++)
            {
                yield return new WaitForFixedUpdate();
                lowest = Mathf.Min(lowest, motor.Velocity.y);
            }

            Assert.AreEqual(-parameters.maxFallSpeed, lowest, 1e-3f);
        }

        [UnityTest]
        public IEnumerator CoyoteTimeAllowsAJumpJustAfterLeavingALedge()
        {
            yield return LedgeJump(0.04f, expectJump: true);
        }

        [UnityTest]
        public IEnumerator CoyoteTimeExpires()
        {
            yield return LedgeJump(0.3f, expectJump: false);
        }

        [UnityTest]
        public IEnumerator JumpBufferTriggersAJumpOnLanding()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 6f, 0f));

            // Press just before touching the ground.
            while (body.position.y - RestHeight > 0.5f)
            {
                yield return new WaitForFixedUpdate();
            }

            Button(true);
            yield return null;
            Button(false);

            float highestSpeed = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                highestSpeed = Mathf.Max(highestSpeed, motor.Velocity.y);
            }

            Assert.Greater(highestSpeed, 1f);
        }

        [UnityTest]
        public IEnumerator JumpBufferExpires()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            CreatePlayer(new Vector3(0f, 14f, 0f));

            // Press while still far above the ground, longer than the buffer before landing.
            while (body.position.y - RestHeight > 6f)
            {
                yield return new WaitForFixedUpdate();
            }

            Button(true);
            yield return null;
            Button(false);

            float highestSpeed = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                highestSpeed = Mathf.Max(highestSpeed, motor.Velocity.y);
            }

            Assert.LessOrEqual(highestSpeed, 0f);
            Assert.IsTrue(motor.IsGrounded);
        }

        // Collisions

        [UnityTest]
        public IEnumerator WallStopsHorizontalMovement()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            Box(new Vector3(6.5f, 3f, 0f), new Vector3(1f, 6f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            yield return Steps(80);

            float expected = 6f - 0.5f - parameters.skinWidth;
            Assert.AreEqual(expected, body.position.x, 0.02f);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator CeilingStopsTheJump()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            Box(new Vector3(0f, 2.75f, 0f), new Vector3(10f, 0.5f, 8f));
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float highest = 0f;
            Button(true);
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, body.position.y);
            }

            // The capsule top may not pass the underside of the ceiling at 2.5.
            Assert.LessOrEqual(highest + 1f, 2.5f + 0.001f);
        }

        [UnityTest]
        public IEnumerator WalksUpAWalkableSlopeWithoutLeavingTheGround()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            float rise = SlopeWithPlateau(startX: 4f, run: 5f, angle: 20f);
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            int airborneSteps = 0;
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!motor.IsGrounded)
                {
                    airborneSteps++;
                }
            }

            Assert.AreEqual(0, airborneSteps);
            Assert.AreEqual(RestHeight + rise, body.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator SlopeSteeperThanTheLimitActsAsAWall()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            SlopeWithPlateau(startX: 4f, run: 2f, angle: 60f);
            CreatePlayer(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            float highest = 0f;
            for (int i = 0; i < 100; i++)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, body.position.y);
            }

            Assert.Less(highest, RestHeight + 0.2f);
        }

        [UnityTest]
        public IEnumerator FallingIntoTheVoidRespawnsAtTheStart()
        {
            Box(new Vector3(-10f, -1f, 0f), new Vector3(20f, 2f, 8f));
            CreatePlayer(new Vector3(-3f, 1.05f, 0f), withRespawn: true);
            yield return Settle();

            Stick(1f);
            bool fell = false;
            bool respawned = false;
            for (int i = 0; i < 300; i++)
            {
                yield return new WaitForFixedUpdate();
                if (body.position.y < -10f)
                {
                    fell = true;
                }
                else if (fell && body.position.y > 0f)
                {
                    respawned = true;
                    break;
                }
            }

            Assert.IsTrue(fell);
            Assert.IsTrue(respawned);
            Assert.AreEqual(-3f, body.position.x, 0.5f);
        }

        [UnityTest]
        public IEnumerator DepthStaysLockedWhileMoving()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
            Box(new Vector3(8.5f, 3f, 0f), new Vector3(1f, 6f, 8f));
            SlopeWithPlateau(startX: -6f, run: 3f, angle: 20f);
            CreatePlayer(new Vector3(-8f, 1.05f, 0.7f));
            yield return Settle();

            Stick(1f);
            float largestDrift = 0f;
            for (int i = 0; i < 160; i++)
            {
                if (i % 40 == 10)
                {
                    Button(true);
                }
                else if (i % 40 == 14)
                {
                    Button(false);
                }

                yield return new WaitForFixedUpdate();
                largestDrift = Mathf.Max(largestDrift, Mathf.Abs(body.position.z - 0.7f));
            }

            Assert.Less(largestDrift, 1e-4f);
        }

        // Devices

        [UnityTest]
        public IEnumerator TwoCharactersRespondOnlyToTheirOwnDevice()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(100f, 2f, 8f));
            CreatePlayer(new Vector3(-20f, 1.05f, 0f));
            CharacterMotor first = motor;
            playerInput.AssignDevices(pad);

            Gamepad secondPad = AddExtraPad();
            TestCharacter second = BuildCharacter(new Vector3(20f, 1.05f, 0f), false);
            second.Input.AssignDevices(secondPad);
            created.Add(second.Object);

            yield return Settle();
            yield return Steps(5);

            // Only the first device is used: only the first character moves.
            Stick(1f);
            yield return Steps(15);
            Assert.Greater(first.Velocity.x, 1f);
            Assert.AreEqual(0f, second.Motor.Velocity.x, 1e-4f);

            // Now both devices at once, in opposite directions.
            Push(secondPad, -1f, false);
            yield return Steps(25);
            Assert.AreEqual(parameters.maxRunSpeed, first.Velocity.x, 1e-3f);
            Assert.AreEqual(-parameters.maxRunSpeed, second.Motor.Velocity.x, 1e-3f);

            // A jump on the second device does not make the first one jump.
            Push(secondPad, -1f, true);
            float firstHighest = 0f;
            float secondHighest = 0f;
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                firstHighest = Mathf.Max(firstHighest, first.Velocity.y);
                secondHighest = Mathf.Max(secondHighest, second.Motor.Velocity.y);
            }

            Assert.LessOrEqual(firstHighest, 0f);
            Assert.Greater(secondHighest, 1f);
        }

        [UnityTest]
        public IEnumerator EmptyAssignmentMeansNoDeviceUntilCleared()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(200f, 2f, 8f));
            CreatePlayer(new Vector3(-90f, 1.05f, 0f));
            yield return Settle();

            playerInput.AssignDevices();
            Stick(1f);
            Button(true);
            float highestSpeed = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return new WaitForFixedUpdate();
                highestSpeed = Mathf.Max(highestSpeed, motor.Velocity.y);
            }

            Assert.AreEqual(0f, motor.Velocity.x, 1e-4f);
            Assert.LessOrEqual(highestSpeed, 0f);

            playerInput.ClearDevices();
            Button(false);
            yield return Steps(20);
            Assert.AreEqual(parameters.maxRunSpeed, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator ChangingDevicesClearsHeldInput()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(200f, 2f, 8f));
            CreatePlayer(new Vector3(-90f, 1.05f, 0f));
            playerInput.AssignDevices(pad);
            yield return Settle();

            Stick(1f);
            Button(true);
            yield return Steps(10);
            Assert.AreEqual(1f, playerInput.Move, 1e-4f);
            Assert.IsTrue(playerInput.JumpHeld);

            // Switch to another device while the first one is still held down.
            Gamepad other = AddExtraPad();
            playerInput.AssignDevices(other);
            Assert.AreEqual(0f, playerInput.Move, 1e-4f);
            Assert.IsFalse(playerInput.JumpHeld);
            Assert.IsFalse(playerInput.ConsumeJumpPressed());

            yield return Steps(40);
            Assert.AreEqual(0f, playerInput.Move, 1e-4f);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator InputWorksAgainAfterTheComponentIsDisabledAndEnabled()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-190f, 1.05f, 0f));
            playerInput.AssignDevices(pad);
            yield return Settle();

            for (int i = 0; i < 3; i++)
            {
                playerInput.enabled = false;
                yield return null;
                playerInput.enabled = true;
                yield return null;
            }

            Stick(1f);
            yield return Steps(25);
            Assert.AreEqual(parameters.maxRunSpeed, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator DevicesAssignedWhileDisabledApplyWhenEnabled()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-190f, 1.05f, 0f));
            yield return Settle();

            Gamepad other = AddExtraPad();
            playerInput.enabled = false;
            playerInput.AssignDevices(other);
            playerInput.enabled = true;

            Stick(1f);
            yield return Steps(15);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator DisconnectingTheGamepadStopsTheCharacter()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-190f, 1.05f, 0f));
            playerInput.AssignDevices(pad);
            yield return Settle();

            Stick(1f);
            yield return Steps(20);
            Assert.AreEqual(parameters.maxRunSpeed, motor.Velocity.x, 1e-3f);

            InputSystem.RemoveDevice(pad);
            yield return Steps(40);

            Assert.AreEqual(0f, playerInput.Move, 1e-4f);
            Assert.IsFalse(playerInput.JumpHeld);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);
        }

        [UnityTest]
        public IEnumerator ReconnectedGamepadControlsTheCharacterAgain()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(400f, 2f, 8f));
            CreatePlayer(new Vector3(-190f, 1.05f, 0f));
            playerInput.AssignDevices(pad);
            yield return Settle();

            Stick(1f);
            yield return Steps(10);
            InputSystem.RemoveDevice(pad);
            yield return Steps(40);
            Assert.AreEqual(0f, motor.Velocity.x, 1e-3f);

            InputSystem.AddDevice(pad);
            Stick(1f);
            yield return Steps(25);
            Assert.AreEqual(parameters.maxRunSpeed, motor.Velocity.x, 1e-3f);
        }

        // Helpers

        private IEnumerator LedgeJump(float delay, bool expectJump)
        {
            Box(new Vector3(-10f, -1f, 0f), new Vector3(20f, 2f, 8f));
            CreatePlayer(new Vector3(-3f, 1.05f, 0f));
            yield return Settle();

            Stick(1f);
            for (int i = 0; i < 200 && motor.IsGrounded; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsFalse(motor.IsGrounded, "The character should have left the ledge.");

            yield return Steps(Mathf.RoundToInt(delay / PhysicsStep));

            Button(true);
            float highestSpeed = 0f;
            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForFixedUpdate();
                highestSpeed = Mathf.Max(highestSpeed, motor.Velocity.y);
            }

            if (expectJump)
            {
                Assert.Greater(highestSpeed, 1f);
            }
            else
            {
                Assert.LessOrEqual(highestSpeed, 0f);
            }
        }

        private static IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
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
