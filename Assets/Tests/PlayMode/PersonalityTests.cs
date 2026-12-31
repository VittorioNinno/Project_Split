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
                p.timeToJumpApex = 0.45f;
                p.fallGravityMultiplier = 2.6f;
                p.maxFallSpeed = 28f;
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
        public IEnumerator SwitchInTheAirKeepsSpeedAndAppliesTheNewGravityAtOnce()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            Button(true);
            yield return Steps(8);
            Assert.IsFalse(motor.IsGrounded);

            float feetBefore = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
            Vector2 velocityBefore = motor.Velocity;

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float feetAfter = body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
            Assert.AreEqual(feetBefore, feetAfter, 1e-4f);
            Assert.AreEqual(velocityBefore, motor.Velocity);

            // The next steps use the gravity of the new personality.
            yield return new WaitForFixedUpdate();
            float speedBefore = motor.Velocity.y;
            yield return new WaitForFixedUpdate();
            float change = motor.Velocity.y - speedBefore;
            Assert.AreEqual(-protector.movementParams.Gravity * PhysicsStep, change, 1e-3f);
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

            settings.backgroundBehavior = previousBackground;
            settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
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
