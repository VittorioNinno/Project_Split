using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the character motor. A virtual gamepad drives the real input path.
    public class CharacterMotorTests
    {
        private const float PhysicsStep = 0.02f;
        private const float RestHeight = 1f + 0.03f;
        private const string ActionsPath = "Assets/Input/PlayerControls.inputactions";

        private readonly List<GameObject> created = new List<GameObject>();

        private readonly List<Gamepad> extraPads = new List<Gamepad>();

        private Gamepad pad;
        private CharacterInput playerInput;
        private float stickX;
        private bool jumpDown;

        private MovementParams parameters;
        private GameObject player;
        private CharacterMotor motor;
        private Rigidbody body;

        [SetUp]
        public void SetUp()
        {
            Assert.AreEqual(PhysicsStep, Time.fixedDeltaTime, 1e-6f, "Tests assume a 50 Hz physics step.");

            pad = InputSystem.AddDevice<Gamepad>();
            stickX = 0f;
            jumpDown = false;

            parameters = ScriptableObject.CreateInstance<MovementParams>();
            parameters.maxRunSpeed = 8f;
            parameters.groundAcceleration = 40f;
            parameters.groundDeceleration = 80f;
            parameters.airAcceleration = 20f;
            parameters.airDeceleration = 10f;
            parameters.jumpHeight = 2.5f;
            parameters.minJumpHeight = 0.8f;
            parameters.timeToJumpApex = 0.4f;
            parameters.coyoteTime = 0.1f;
            parameters.jumpBufferTime = 0.12f;
            parameters.fallGravityMultiplier = 2f;
            parameters.maxFallSpeed = 20f;
            parameters.maxSlopeAngle = 40f;
            parameters.skinWidth = 0.03f;
            parameters.groundCheckDistance = 0.05f;
            parameters.groundSnapDistance = 0.3f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject createdObject in created)
            {
                if (createdObject != null)
                {
                    Object.DestroyImmediate(createdObject);
                }
            }

            created.Clear();

            if (player != null)
            {
                Object.DestroyImmediate(player);
            }

            Object.DestroyImmediate(parameters);

            if (pad != null && pad.added)
            {
                InputSystem.RemoveDevice(pad);
            }

            foreach (Gamepad extra in extraPads)
            {
                if (extra != null && extra.added)
                {
                    InputSystem.RemoveDevice(extra);
                }
            }

            extraPads.Clear();
        }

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
        public IEnumerator QuickTapReachesTheMinimumHeight([Values(1, 3)] int heldFrames)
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

        private void Stick(float x)
        {
            stickX = x;
            PushInput();
        }

        private void Button(bool down)
        {
            jumpDown = down;
            PushInput();
        }

        private void PushInput()
        {
            Push(pad, stickX, jumpDown);
        }

        private static void Push(Gamepad gamepad, float x, bool jump)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState
            {
                leftStick = new Vector2(x, 0f),
                buttons = jump ? 1u << (int)GamepadButton.South : 0u
            });
        }

        private Gamepad AddExtraPad()
        {
            Gamepad extra = InputSystem.AddDevice<Gamepad>();
            extraPads.Add(extra);
            return extra;
        }

        private static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        // Waits until the character has landed and stopped moving vertically.
        private IEnumerator Settle()
        {
            for (int i = 0; i < 200 && !motor.IsGrounded; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            yield return Steps(5);
            Assert.IsTrue(motor.IsGrounded, "The character did not land.");
        }

        private GameObject Box(Vector3 center, Vector3 size, float rotationZ = 0f)
        {
            var box = new GameObject("TestBox");
            box.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, rotationZ));
            box.AddComponent<BoxCollider>().size = size;
            created.Add(box);
            return box;
        }

        // Builds a ramp from the floor at startX and a flat plateau after it. Returns the ramp height.
        private float SlopeWithPlateau(float startX, float run, float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            float rise = Mathf.Tan(radians) * run;
            float length = run / Mathf.Cos(radians);

            Vector2 normal = new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians));
            Vector2 middle = new Vector2(startX + run * 0.5f, rise * 0.5f) - normal * 0.5f;
            Box(new Vector3(middle.x, middle.y, 0f), new Vector3(length, 1f, 8f), angle);

            float plateauLength = 20f;
            Box(new Vector3(startX + run + plateauLength * 0.5f, rise - 2f, 0f), new Vector3(plateauLength, 4f, 8f));
            return rise;
        }

        private void CreatePlayer(Vector3 position, bool withRespawn = false)
        {
            TestCharacter character = BuildCharacter(position, withRespawn);
            player = character.Object;
            motor = character.Motor;
            body = character.Body;
            playerInput = character.Input;
        }

        private TestCharacter BuildCharacter(Vector3 position, bool withRespawn)
        {
            var characterObject = new GameObject("TestPlayer");
            characterObject.SetActive(false);
            characterObject.transform.position = position;

            var capsule = characterObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            var characterBody = characterObject.AddComponent<Rigidbody>();
            characterBody.isKinematic = true;

            var input = characterObject.AddComponent<CharacterInput>();
            SetField(input, "actionsAsset", LoadActions());

            var characterMotor = characterObject.AddComponent<CharacterMotor>();
            SetField(characterMotor, "input", input);
            SetField(characterMotor, "parameters", parameters);

            if (withRespawn)
            {
                characterObject.AddComponent<FallRespawn>();
            }

            characterObject.SetActive(true);
            return new TestCharacter { Object = characterObject, Motor = characterMotor, Body = characterBody, Input = input };
        }

        private struct TestCharacter
        {
            public GameObject Object;
            public CharacterMotor Motor;
            public Rigidbody Body;
            public CharacterInput Input;
        }

        private static InputActionAsset LoadActions()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            Assert.IsNotNull(asset, "Missing input actions asset at " + ActionsPath);
            return asset;
#else
            Assert.Fail("The input actions asset can only be loaded in the Editor.");
            return null;
#endif
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name);
            field.SetValue(target, value);
        }
    }
}
