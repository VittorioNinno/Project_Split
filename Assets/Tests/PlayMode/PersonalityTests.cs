using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for personalities: applying them, switching with room checks, and cycling with input.
    public class PersonalityTests : CharacterTestFixture
    {
        private readonly List<Object> createdAssets = new List<Object>();

        private PersonalityDefinition perfectionist;
        private PersonalityDefinition child;
        private PersonalityDefinition protector;

        private PersonalityBody personalityBody;
        private Renderer visual;
        private Keyboard keyboard;

        private int appliedCount;
        private int rejectedCount;
        private PersonalityDefinition lastRejected;

        [SetUp]
        public void CreatePersonalities()
        {
            perfectionist = MakePersonality("Perfectionist", Color.blue, parameters, 2f, 0.5f);

            MovementParams childMovement = CopyParameters(p =>
            {
                p.maxRunSpeed = 9.5f;
                p.groundAcceleration = 80f;
                p.groundDeceleration = 100f;
                p.airAcceleration = 40f;
                p.airDeceleration = 20f;
                p.jumpHeight = 3f;
                p.minJumpHeight = 0.9f;
                p.timeToJumpApex = 0.36f;
            });
            child = MakePersonality("Child", Color.yellow, childMovement, 1.2f, 0.35f);

            MovementParams protectorMovement = CopyParameters(p =>
            {
                p.maxRunSpeed = 5.5f;
                p.groundAcceleration = 30f;
                p.groundDeceleration = 50f;
                p.airAcceleration = 15f;
                p.airDeceleration = 8f;
                p.jumpHeight = 1.8f;
                p.minJumpHeight = 0.6f;
                p.timeToJumpApex = 0.25f;
                p.fallGravityMultiplier = 2f;
                p.maxFallSpeed = 30f;
            });
            protector = MakePersonality("Protector", Color.red, protectorMovement, 2.6f, 0.7f);

            appliedCount = 0;
            rejectedCount = 0;
            lastRejected = null;
        }

        [TearDown]
        public void DestroyPersonalityAssets()
        {

            foreach (Object asset in createdAssets)
            {
                Object.DestroyImmediate(asset);
            }

            createdAssets.Clear();

            if (keyboard != null && keyboard.added)
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        // Applying a personality

        [UnityTest]
        public IEnumerator InitialPersonalityIsAppliedToTheBody()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            var capsule = player.GetComponent<CapsuleCollider>();
            AssertCurrent(child);
            Assert.AreEqual(1.2f, capsule.height, 1e-4f);
            Assert.AreEqual(0.35f, capsule.radius, 1e-4f);
            Assert.AreSame(child.movementParams, motor.Parameters);
        }

        [UnityTest]
        public IEnumerator SwitchChangesBodyMovementAndAppearance()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            var capsule = player.GetComponent<CapsuleCollider>();
            Assert.AreEqual(2.6f, capsule.height, 1e-4f);
            Assert.AreEqual(0.7f, capsule.radius, 1e-4f);
            Assert.AreSame(protector.movementParams, motor.Parameters);
            Assert.AreEqual(1, appliedCount);

            Assert.AreEqual(1.4f, visual.transform.localScale.x, 1e-4f);
            Assert.AreEqual(1.3f, visual.transform.localScale.y, 1e-4f);
            Assert.AreEqual(1.4f, visual.transform.localScale.z, 1e-4f);

            var block = new MaterialPropertyBlock();
            visual.GetPropertyBlock(block);
            Assert.AreEqual(Color.red, block.GetColor("_BaseColor"));
        }

        [UnityTest]
        public IEnumerator SwitchKeepsTheFeetAndTheVelocity()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return Steps(20);

            foreach (PersonalityDefinition target in new[] { child, protector, perfectionist })
            {
                float feetBefore = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
                Vector2 velocityBefore = motor.Velocity;

                Assert.IsTrue(personalityBody.TrySwitchTo(target));

                float feetAfter = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
                Assert.AreEqual(feetBefore, feetAfter, 1e-4f);
                Assert.AreEqual(velocityBefore, motor.Velocity);
                yield return Steps(3);
            }
        }

        [UnityTest]
        public IEnumerator SwitchWhileRisingKeepsTheHeightLeftToClimb()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(8);
            Assert.IsFalse(motor.IsGrounded);
            Assert.Greater(motor.Velocity.y, 0f);

            float feetBefore = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
            float speedBefore = motor.Velocity.y;
            float heightLeftBefore = speedBefore * speedBefore / (2f * perfectionist.movementParams.Gravity);

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float feetAfter = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
            Assert.AreEqual(feetBefore, feetAfter, 1e-4f);

            float speedAfter = motor.Velocity.y;
            Assert.AreEqual(speedBefore * Mathf.Sqrt(protector.movementParams.Gravity / perfectionist.movementParams.Gravity), speedAfter, 1e-4f);
            float heightLeftAfter = speedAfter * speedAfter / (2f * protector.movementParams.Gravity);
            Assert.AreEqual(heightLeftBefore, heightLeftAfter, 1e-3f);

            // The next step uses the gravity of the new personality.
            yield return new WaitForFixedUpdate();
            float speedNow = motor.Velocity.y;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(-protector.movementParams.Gravity * PhysicsStep, motor.Velocity.y - speedNow, 1e-3f);
        }

        [UnityTest]
        public IEnumerator SwitchAfterEarlyReleaseUsesTheGravityActingNow()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            float releaseHeight = perfectionist.movementParams.minJumpHeight + 0.3f;
            for (int step = 0; step < 60 && FeetHeight() < releaseHeight; step++)
            {
                yield return new WaitForFixedUpdate();
            }

            // Past the minimum height the jump is cut short and gravity is heavier while still rising.
            Button(false);
            yield return Steps(2);
            Assert.Greater(motor.Velocity.y, 0f);

            MovementParams oldMovement = perfectionist.movementParams;
            MovementParams newMovement = protector.movementParams;
            float oldGravity = oldMovement.Gravity * oldMovement.fallGravityMultiplier;
            float newGravity = newMovement.Gravity * newMovement.fallGravityMultiplier;
            float speedBefore = motor.Velocity.y;
            float heightLeftBefore = speedBefore * speedBefore / (2f * oldGravity);

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float speedAfter = motor.Velocity.y;
            Assert.AreEqual(speedBefore * Mathf.Sqrt(newGravity / oldGravity), speedAfter, 1e-4f);
            Assert.AreEqual(heightLeftBefore, speedAfter * speedAfter / (2f * newGravity), 1e-3f);
        }

        [UnityTest]
        public IEnumerator SwitchWhileFallingKeepsTheSpeed()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(25);
            Button(false);
            Assert.Less(motor.Velocity.y, 0f);
            Assert.IsFalse(motor.IsGrounded);

            Vector2 velocityBefore = motor.Velocity;
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Assert.AreEqual(velocityBefore, motor.Velocity);
        }

        [UnityTest]
        public IEnumerator ProtectorIsHeavierThanChildAndJumpsAsHighAsDesigned()
        {
            Assert.Greater(protector.movementParams.Gravity, child.movementParams.Gravity);
            Assert.Greater(
                protector.movementParams.Gravity * protector.movementParams.fallGravityMultiplier,
                child.movementParams.Gravity * child.movementParams.fallGravityMultiplier);
            Assert.AreEqual(1.8f, protector.movementParams.jumpHeight, 1e-4f);

            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), protector);
            yield return SettleAndResetCounters();

            Button(true);
            float peak = 0f;
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            Assert.AreEqual(1.8f, peak, 0.05f);
        }

        [UnityTest]
        public IEnumerator MinimumJumpStillWorksAfterASwitch()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(2);
            Button(false);
            Assert.IsTrue(personalityBody.TrySwitchTo(child));

            float peak = 0f;
            for (int step = 0; step < 60; step++)
            {
                yield return new WaitForFixedUpdate();
                peak = Mathf.Max(peak, FeetHeight());
            }

            Assert.GreaterOrEqual(peak, child.movementParams.minJumpHeight - 0.1f);
            Assert.Less(peak, child.movementParams.jumpHeight);
        }

        [UnityTest]
        public IEnumerator JumpHeightHoldsAtLowFrameRates()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            PersonalityDefinition[] all = { perfectionist, child, protector };
            foreach (float framesPerSecond in new[] { 60f, 30f, 15f })
            {
                SetFramesPerSecond(framesPerSecond);
                int frames = Mathf.CeilToInt(framesPerSecond * 1.4f);

                foreach (PersonalityDefinition start in all)
                {
                    for (int pattern = 0; pattern < 2; pattern++)
                    {
                        for (int parameter = 1; parameter <= 12; parameter++)
                        {
                            yield return Jump(start, pattern, parameter, frames, _ => { });
                        }
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator NoSwitchPatternExceedsTheJumpHeightOfTheStartingPersonality()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            PersonalityDefinition[] all = { perfectionist, child, protector };
            foreach (PersonalityDefinition start in all)
            {
                // Single switches at every step, and repeated switches every few steps.
                for (int pattern = 0; pattern < 2; pattern++)
                {
                    for (int parameter = 1; parameter <= 30; parameter++)
                    {
                        float peak = 0f;
                        yield return Jump(start, pattern, parameter, 70, value => peak = value);
                        Assert.LessOrEqual(peak, start.movementParams.jumpHeight + 0.1f,
                            "Started as " + start.personalityName + ", pattern " + pattern + ", parameter " + parameter);
                    }
                }
            }

        }

        [UnityTest]
        public IEnumerator SwitchesAreInstantAndCanFollowEachOtherInTheAir()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(5);

            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Assert.IsTrue(personalityBody.TrySwitchTo(protector));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            Assert.AreEqual(3, appliedCount);
        }

        // Room checks

        [UnityTest]
        public IEnumerator SwitchIsRefusedUnderALowCeiling()
        {
            Floor();
            Box(new Vector3(0f, 2f, 0f), new Vector3(20f, 1f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Vector3 before = body.position;
            Assert.IsFalse(personalityBody.TrySwitchTo(perfectionist));

            AssertCurrent(child);
            Assert.AreEqual(1.2f, player.GetComponent<CapsuleCollider>().height, 1e-4f);
            Assert.AreSame(child.movementParams, motor.Parameters);
            Assert.AreEqual(before, body.position);
            Assert.AreEqual(1, rejectedCount);
            Assert.AreSame(perfectionist, lastRejected);
            Assert.AreEqual(0, appliedCount);
        }

        [UnityTest]
        public IEnumerator WallOnTheRightIsAvoidedByNudgingLeft()
        {
            Floor();
            Box(new Vector3(3.5f, 3f, 0f), new Vector3(1f, 6f, 8f));
            float startX = 3f - child.capsuleRadius - 0.03f;
            CreatePersonalityPlayer(new Vector3(startX, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float shift = startX - body.position.x;
            Assert.Greater(shift, 0.3f);
            Assert.LessOrEqual(shift, 0.35f + 0.03f + 1e-3f);
            Assert.Less(body.position.x + protector.capsuleRadius, 3f);

            yield return Steps(20);
            Assert.IsTrue(motor.IsGrounded);
            Assert.Less(body.position.x + protector.capsuleRadius, 3f);
        }

        [UnityTest]
        public IEnumerator WallOnTheLeftIsAvoidedByNudgingRight()
        {
            Floor();
            Box(new Vector3(-3.5f, 3f, 0f), new Vector3(1f, 6f, 8f));
            float startX = -3f + child.capsuleRadius + 0.03f;
            CreatePersonalityPlayer(new Vector3(startX, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float shift = body.position.x - startX;
            Assert.Greater(shift, 0.3f);
            Assert.LessOrEqual(shift, 0.35f + 0.03f + 1e-3f);
            Assert.Greater(body.position.x - protector.capsuleRadius, -3f);

            yield return Steps(20);
            Assert.IsTrue(motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator SwitchOnASlopeKeepsTheFeetAndStaysOnTheGround()
        {
            Floor();
            SlopeWithPlateau(startX: 4f, run: 5f, angle: 20f);
            CreatePersonalityPlayer(new Vector3(6.5f, 4f, 0f), child);
            yield return SettleAndResetCounters();

            float feetBefore = body.position.y - child.capsuleHeight * 0.5f;
            float xBefore = body.position.x;

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float feetAfter = body.position.y - protector.capsuleHeight * 0.5f;
            Assert.AreEqual(feetBefore, feetAfter, 1e-4f);
            Assert.LessOrEqual(Mathf.Abs(body.position.x - xBefore), 0.35f + 0.03f + 1e-3f);

            yield return Steps(20);
            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(feetBefore, body.position.y - protector.capsuleHeight * 0.5f, 0.1f);
        }

        [UnityTest]
        public IEnumerator NarrowPassageRefusesABodyThatIsTooWide()
        {
            Floor();
            Box(new Vector3(-1f, 3f, 0f), new Vector3(1f, 6f, 8f));
            Box(new Vector3(1f, 3f, 0f), new Vector3(1f, 6f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Vector3 before = body.position;
            Assert.IsFalse(personalityBody.TrySwitchTo(perfectionist));
            Assert.AreEqual(before, body.position);
            Assert.AreEqual(1, rejectedCount);
        }

        [UnityTest]
        public IEnumerator NarrowPassageAcceptsABodyThatFitsAfterANudge()
        {
            Floor();
            Box(new Vector3(-1.1f, 3f, 0f), new Vector3(1f, 6f, 8f));
            Box(new Vector3(1.1f, 3f, 0f), new Vector3(1f, 6f, 8f));
            float startX = -0.6f + child.capsuleRadius + 0.03f;
            CreatePersonalityPlayer(new Vector3(startX, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));

            Assert.Greater(body.position.x - perfectionist.capsuleRadius, -0.6f);
            Assert.Less(body.position.x + perfectionist.capsuleRadius, 0.6f);
            yield return Steps(20);
            Assert.IsTrue(motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator NudgeNeverCarriesTheBodyThroughAWall()
        {
            Floor();
            float wallFace = 1f;
            Box(new Vector3(wallFace + 0.01f, 3f, 0f), new Vector3(0.02f, 6f, 8f));
            float startX = wallFace - child.capsuleRadius - 0.03f;
            float blockFace = startX - child.capsuleRadius - 0.03f;
            Box(new Vector3(blockFace - 0.5f, 3f, 0f), new Vector3(1f, 6f, 8f));
            CreatePersonalityPlayer(new Vector3(startX, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            Vector3 before = body.position;
            Assert.IsFalse(personalityBody.TrySwitchTo(perfectionist));

            Assert.AreEqual(before, body.position);
            Assert.Less(body.position.x, wallFace);
        }

        // Input

        [UnityTest]
        public IEnumerator ShoulderButtonsCycleThroughThePersonalitiesInOrder()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(child);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(protector);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(perfectionist);

            yield return PressShoulder(GamepadButton.LeftShoulder);
            AssertCurrent(protector);
            yield return PressShoulder(GamepadButton.LeftShoulder);
            AssertCurrent(child);
        }

        [UnityTest]
        public IEnumerator QAndECycleThroughThePersonalitiesFromTheKeyboard()
        {
            // A keyboard does not run while the Editor is out of focus, unless the settings allow it.
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior previousBackground = settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            try
            {
                Floor();
                CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return SettleAndResetCounters();

                yield return PressKey(Key.E);
                AssertCurrent(child);
                yield return PressKey(Key.Q);
                AssertCurrent(perfectionist);
                yield return PressKey(Key.Q);
                AssertCurrent(protector);
            }
            finally
            {
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
            }
        }

        [UnityTest]
        public IEnumerator ButtonSwitchWorksInTheAirWithoutWaiting()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(6);
            Assert.IsFalse(motor.IsGrounded);

            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(child);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(protector);
        }

        [UnityTest]
        public IEnumerator RefusedSwitchKeepsThePersonalityAndRaisesTheEvent()
        {
            Floor();
            Box(new Vector3(0f, 2f, 0f), new Vector3(20f, 1f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return SettleAndResetCounters();

            yield return PressShoulder(GamepadButton.RightShoulder);

            AssertCurrent(child);
            Assert.AreEqual(1, rejectedCount);
            Assert.AreSame(protector, lastRejected);
        }

        // Co-op

        [UnityTest]
        public IEnumerator BodiesWithoutASwitcherKeepTheirOwnPersonality()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(-5f, 1.05f, 0f), perfectionist);
            PersonalityBody first = personalityBody;

            TestCharacter second = BuildCharacter(new Vector3(5f, 1.05f, 0f), false, (characterObject, input, characterMotor) =>
            {
                var secondBody = characterObject.AddComponent<PersonalityBody>();
                SetField(secondBody, "motor", characterMotor);
                SetField(secondBody, "initialPersonality", protector);
            });
            created.Add(second.Object);
            yield return SettleAndResetCounters();

            Assert.IsTrue(first.TrySwitchTo(child));

            var secondBodyComponent = second.Object.GetComponent<PersonalityBody>();
            Assert.AreSame(protector, secondBodyComponent.Current);
            Assert.AreSame(protector.movementParams, second.Motor.Parameters);
            Assert.AreEqual(2.6f, second.Object.GetComponent<CapsuleCollider>().height, 1e-4f);
        }

        // Helpers

        // Waits for the character to land, then forgets the events of the initial personality.
        private IEnumerator SettleAndResetCounters()
        {
            yield return Settle();
            appliedCount = 0;
            rejectedCount = 0;
            lastRejected = null;
        }

        private void AssertCurrent(PersonalityDefinition expected)
        {
            string actual = personalityBody.Current != null ? personalityBody.Current.personalityName : "none";
            Assert.AreSame(expected, personalityBody.Current, "Expected " + expected.personalityName + " but it was " + actual + " (applied " + appliedCount + ", rejected " + rejectedCount + ")");
        }

        private float FeetHeight()
        {
            return body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
        }

        // Jumps with the button held. Pattern 0 switches once to every other personality at the given step;
        // pattern 1 cycles to the next personality every given number of steps.
        private IEnumerator Jump(PersonalityDefinition start, int pattern, int parameter, int frames, System.Action<float> reportPeak)
        {
            PersonalityDefinition[] all = { perfectionist, child, protector };

            foreach (PersonalityDefinition single in all)
            {
                if (pattern == 0 && single == start)
                {
                    continue;
                }

                if (pattern == 1 && single != all[0])
                {
                    continue;
                }

                personalityBody.TrySwitchTo(start);
                motor.Teleport(new Vector3(0f, start.capsuleHeight * 0.5f + 0.03f, 0f));
                Button(false);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Button(true);

                // The jump starts on the first physics step after the press, which can be a few frames away.
                for (int wait = 0; wait < 10 && motor.IsGrounded; wait++)
                {
                    yield return new WaitForFixedUpdate();
                }

                float peak = 0f;
                int next = 0;
                for (int step = 0; step < frames; step++)
                {
                    yield return new WaitForFixedUpdate();

                    if (pattern == 0 && step == parameter)
                    {
                        personalityBody.TrySwitchTo(single);
                    }
                    else if (pattern == 1 && step % parameter == 0)
                    {
                        next = (next + 1) % all.Length;
                        personalityBody.TrySwitchTo(all[next]);
                    }

                    peak = Mathf.Max(peak, FeetHeight());
                }

                reportPeak(Mathf.Max(peak, 0f));
                Assert.LessOrEqual(peak, start.movementParams.jumpHeight + 0.1f,
                    "Started as " + start.personalityName + ", pattern " + pattern + ", parameter " + parameter + ", " + Mathf.RoundToInt(1f / Time.captureDeltaTime) + " frames per second");
            }
        }

        private void Floor()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
        }

        private PersonalityDefinition MakePersonality(string personalityName, Color color, MovementParams movement, float height, float radius)
        {
            var definition = ScriptableObject.CreateInstance<PersonalityDefinition>();
            definition.personalityName = personalityName;
            definition.color = color;
            definition.movementParams = movement;
            definition.capsuleHeight = height;
            definition.capsuleRadius = radius;
            createdAssets.Add(definition);
            return definition;
        }

        private MovementParams CopyParameters(System.Action<MovementParams> change)
        {
            MovementParams copy = Object.Instantiate(parameters);
            change(copy);
            createdAssets.Add(copy);
            return copy;
        }

        private void CreatePersonalityPlayer(Vector3 position, PersonalityDefinition initial)
        {
            TestCharacter character = BuildCharacter(position, false, (characterObject, input, characterMotor) =>
            {
                GameObject visualObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(visualObject.GetComponent<Collider>());
                visualObject.transform.SetParent(characterObject.transform, false);

                var bodyComponent = characterObject.AddComponent<PersonalityBody>();
                SetField(bodyComponent, "motor", characterMotor);
                SetField(bodyComponent, "initialPersonality", initial);

                var appearance = characterObject.AddComponent<PersonalityAppearance>();
                SetField(appearance, "body", bodyComponent);
                SetField(appearance, "visual", visualObject.GetComponent<Renderer>());

                var switcher = characterObject.AddComponent<PersonalitySwitcher>();
                SetField(switcher, "input", input);
                SetField(switcher, "body", bodyComponent);
                SetField(switcher, "personalities", new[] { perfectionist, child, protector });

                bodyComponent.Applied += _ => appliedCount++;
                bodyComponent.Rejected += rejected =>
                {
                    rejectedCount++;
                    lastRejected = rejected;
                };
            });

            player = character.Object;
            motor = character.Motor;
            body = character.Body;
            playerInput = character.Input;
            personalityBody = player.GetComponent<PersonalityBody>();
            visual = player.GetComponentInChildren<MeshRenderer>();
        }

        private IEnumerator PressShoulder(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState { buttons = 1u << (int)button });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }

        private IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}
