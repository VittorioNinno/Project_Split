using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ProjectSplit.Character.Tests
{
    // Shared setup for the character play mode tests: a virtual gamepad, test parameters and a level builder.
    public abstract class CharacterTestFixture
    {
        protected const float PhysicsStep = 0.02f;
        protected const float RestHeight = 1f + 0.03f;
        private const string ActionsPath = "Assets/Input/PlayerControls.inputactions";

        protected readonly List<GameObject> created = new List<GameObject>();

        protected readonly List<Gamepad> extraPads = new List<Gamepad>();

        protected Gamepad pad;
        protected CharacterInput playerInput;
        protected float stickX;
        protected bool jumpDown;
        protected bool abilityDown;

        private float previousTimeScale;
        private float previousFixedDeltaTime;

        protected MovementParams parameters;
        protected GameObject player;
        protected CharacterMotor motor;
        protected Rigidbody body;

        [SetUp]
        public void SetUp()
        {
            Assert.AreEqual(PhysicsStep, Time.fixedDeltaTime, 1e-6f, "Tests assume a 50 Hz physics step.");

            // One fixed physics step per frame, independent of real time.
            previousTimeScale = Time.timeScale;
            previousFixedDeltaTime = Time.fixedDeltaTime;
            Time.timeScale = 1f;
            SetFramesPerSecond(1f / PhysicsStep);

            pad = InputSystem.AddDevice<Gamepad>();
            stickX = 0f;
            jumpDown = false;
            abilityDown = false;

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

            Time.captureDeltaTime = 0f;
            Time.timeScale = previousTimeScale;
            Time.fixedDeltaTime = previousFixedDeltaTime;
        }

        // Fixes the duration of every frame. Below 50 frames per second, each frame runs several physics steps.
        protected static void SetFramesPerSecond(float framesPerSecond)
        {
            Time.captureDeltaTime = 1f / framesPerSecond;
        }


        protected void Stick(float x)
        {
            stickX = x;
            PushInput();
        }

        protected void Button(bool down)
        {
            jumpDown = down;
            PushInput();
        }

        protected void AbilityButton(bool down)
        {
            abilityDown = down;
            PushInput();
        }

        protected void PushInput()
        {
            Push(pad, stickX, jumpDown, abilityDown);
        }

        protected static void Push(Gamepad gamepad, float x, bool jump, bool dash = false)
        {
            uint buttons = (jump ? 1u << (int)GamepadButton.South : 0u) | (dash ? 1u << (int)GamepadButton.West : 0u);
            InputSystem.QueueStateEvent(gamepad, new GamepadState
            {
                leftStick = new Vector2(x, 0f),
                buttons = buttons
            });
        }

        protected Gamepad AddExtraPad()
        {
            Gamepad extra = InputSystem.AddDevice<Gamepad>();
            extraPads.Add(extra);
            return extra;
        }

        protected static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        // Waits until the character has landed and stopped moving vertically.
        protected IEnumerator Settle()
        {
            for (int i = 0; i < 200 && !motor.IsGrounded; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            yield return Steps(5);
            Assert.IsTrue(motor.IsGrounded, "The character did not land.");
        }

        protected GameObject Box(Vector3 center, Vector3 size, float rotationZ = 0f)
        {
            var box = new GameObject("TestBox");
            box.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, rotationZ));
            box.AddComponent<BoxCollider>().size = size;
            created.Add(box);
            return box;
        }

        // Builds a moving platform. The fields are set before the object is activated, so the path is read in its Awake.
        protected MovingPlatform BuildPlatform(Vector3 center, Vector3 size, Vector2[] points, float speed, float pause = 0f, MovingPlatform.PathMode mode = MovingPlatform.PathMode.PingPong)
        {
            var platformObject = new GameObject("TestPlatform");
            platformObject.SetActive(false);
            platformObject.transform.position = center;
            platformObject.AddComponent<BoxCollider>().size = size;

            var platform = platformObject.AddComponent<MovingPlatform>();
            SetField(platform, "points", points);
            SetField(platform, "speed", speed);
            SetField(platform, "pauseAtPoints", pause);
            SetField(platform, "mode", mode);

            platformObject.SetActive(true);
            created.Add(platformObject);
            return platform;
        }

        // Builds an unstable platform with a look, as an object with a collider and a child without one.
        protected UnstablePlatform BuildUnstablePlatform(Vector3 center, Vector3 size, float amplitude, float tilt = 0f, int seed = 1)
        {
            var platformObject = new GameObject("TestUnstablePlatform");
            platformObject.SetActive(false);
            platformObject.transform.position = center;
            platformObject.AddComponent<BoxCollider>().size = size;

            GameObject look = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(look.GetComponent<Collider>());
            look.transform.SetParent(platformObject.transform, false);
            look.transform.localScale = size;

            var platform = platformObject.AddComponent<UnstablePlatform>();
            SetField(platform, "amplitude", amplitude);
            SetField(platform, "speed", 1f);
            SetField(platform, "tilt", tilt);
            SetField(platform, "seed", seed);
            SetField(platform, "slopeReference", parameters);
            SetField(platform, "settleDuration", 0.5f);
            SetField(platform, "destabilizeDuration", 1f);
            SetField(platform, "visual", look.transform);

            platformObject.SetActive(true);
            created.Add(platformObject);
            return platform;
        }

        // Builds a ramp from the floor at startX and a flat plateau after it. Returns the ramp height.
        protected float SlopeWithPlateau(float startX, float run, float angle)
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

        protected void CreatePlayer(Vector3 position, bool withRespawn = false)
        {
            TestCharacter character = BuildCharacter(position, withRespawn);
            player = character.Object;
            motor = character.Motor;
            body = character.Body;
            playerInput = character.Input;
        }

        // Builds a character. The configure callback runs before the object is activated,
        // so extra components can receive their references before their Awake.
        protected TestCharacter BuildCharacter(Vector3 position, bool withRespawn, System.Action<GameObject, CharacterInput, CharacterMotor> configure = null)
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

            configure?.Invoke(characterObject, input, characterMotor);

            characterObject.SetActive(true);
            return new TestCharacter { Object = characterObject, Motor = characterMotor, Body = characterBody, Input = input };
        }

        protected struct TestCharacter
        {
            public GameObject Object;
            public CharacterMotor Motor;
            public Rigidbody Body;
            public CharacterInput Input;
        }

        protected static InputActionAsset LoadActions()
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

        protected static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field " + name);
            field.SetValue(target, value);
        }
    }
}
