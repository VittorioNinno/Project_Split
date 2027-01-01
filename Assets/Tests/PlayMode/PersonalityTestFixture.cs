using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ProjectSplit.Character.Tests
{
    // Shared setup for the personality and ability tests: three personalities and a character that wears them.
    public abstract class PersonalityTestFixture : CharacterTestFixture
    {
        protected readonly List<Object> createdAssets = new List<Object>();

        protected PersonalityDefinition perfectionist;
        protected PersonalityDefinition child;
        protected PersonalityDefinition protector;

        protected PersonalityBody personalityBody;
        protected Renderer visual;
        protected Keyboard keyboard;
        protected StabilizeEmitter stabilizeEmitter;
        protected StabilizeWave stabilizeWave;

        protected int appliedCount;
        protected int rejectedCount;
        protected PersonalityDefinition lastRejected;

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

        // Waits for the character to land, then forgets the events of the initial personality.
        protected IEnumerator SettleAndResetCounters()
        {
            yield return Settle();
            appliedCount = 0;
            rejectedCount = 0;
            lastRejected = null;
        }

        protected void AssertCurrent(PersonalityDefinition expected)
        {
            string actual = personalityBody.Current != null ? personalityBody.Current.personalityName : "none";
            Assert.AreSame(expected, personalityBody.Current, "Expected " + expected.personalityName + " but it was " + actual + " (applied " + appliedCount + ", rejected " + rejectedCount + ")");
        }

        protected float FeetHeight()
        {
            return body.position.y - player.GetComponent<CapsuleCollider>().height * 0.5f;
        }

        protected void Floor()
        {
            Box(new Vector3(0f, -1f, 0f), new Vector3(60f, 2f, 8f));
        }

        protected PersonalityDefinition MakePersonality(string personalityName, Color color, MovementParams movement, float height, float radius)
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

        protected MovementParams CopyParameters(System.Action<MovementParams> change)
        {
            MovementParams copy = Object.Instantiate(parameters);
            change(copy);
            createdAssets.Add(copy);
            return copy;
        }

        protected void CreatePersonalityPlayer(Vector3 position, PersonalityDefinition initial)
        {
            TestCharacter character = BuildCharacter(position, false, (characterObject, input, characterMotor) =>
            {
                GameObject visualObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(visualObject.GetComponent<Collider>());
                visualObject.transform.SetParent(characterObject.transform, false);

                var abilitiesComponent = characterObject.AddComponent<CharacterAbilities>();
                SetField(characterMotor, "abilities", abilitiesComponent);

                var waveObject = new GameObject("Wave");
                waveObject.transform.SetParent(characterObject.transform, false);
                var wave = waveObject.AddComponent<StabilizeWave>();
                var emitter = characterObject.AddComponent<StabilizeEmitter>();
                SetField(emitter, "abilities", abilitiesComponent);
                SetField(emitter, "wave", wave);
                stabilizeEmitter = emitter;
                stabilizeWave = wave;

                var bodyComponent = characterObject.AddComponent<PersonalityBody>();
                SetField(bodyComponent, "motor", characterMotor);
                SetField(bodyComponent, "abilities", abilitiesComponent);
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

        protected IEnumerator PressShoulder(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState { buttons = 1u << (int)button });
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }

        protected IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        // Jumps with the button held. Pattern 0 switches once to every other personality at the given step;
        // pattern 1 cycles to the next personality every given number of steps.
        protected IEnumerator Jump(PersonalityDefinition start, int pattern, int parameter, int frames, System.Action<float> reportPeak)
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
    }
}
