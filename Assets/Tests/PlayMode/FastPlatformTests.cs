using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the fast platforms: the option to stop them with Stabilize, the grip speed and the trail.
    public class FastPlatformTests : PersonalityTestFixture
    {
        private const float FastSpeed = 14f;
        private const float GripSpeed = 6f;
        private static readonly Vector3 PlatformSize = new Vector3(7f, 0.5f, 8f);

        private StabilizeAbility stabilize;
        private DoubleJumpAbility doubleJump;

        [SetUp]
        public void CreateAbilities()
        {
            stabilize = ScriptableObject.CreateInstance<StabilizeAbility>();
            stabilize.radius = 6f;
            stabilize.duration = 4f;
            stabilize.cooldown = 1f;
            stabilize.waveDuration = 0.35f;
            createdAssets.Add(stabilize);
            perfectionist.abilities = new AbilityDefinition[] { stabilize };

            doubleJump = ScriptableObject.CreateInstance<DoubleJumpAbility>();
            doubleJump.jumpHeight = 2f;
            createdAssets.Add(doubleJump);
            child.abilities = new AbilityDefinition[] { doubleJump };
        }

        // The option

        [UnityTest]
        public IEnumerator StoppingIsOffByDefaultAndStabilizeLeavesThePlatformMoving()
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, 10f, 0f), PlatformSize, new[] { new Vector2(0f, 20f) }, FastSpeed);
            yield return Steps(10);

            Assert.IsFalse(platform.IsStoppable);
            Assert.IsFalse(platform.AcceptsStabilize);

            platform.Stabilize(4f);
            yield return Steps(30);

            Assert.AreEqual(FastSpeed, platform.CurrentSpeed, 0.2f);
            Assert.AreEqual(StabilityState.Unstable, platform.State);
        }

        [UnityTest]
        public IEnumerator StabilizeStopsAStoppablePlatformWhereItIsWithAVeryShortBrake()
        {
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 10f, 0f), new[] { new Vector2(0f, 40f) });
            yield return Steps(10);
            Assert.IsTrue(platform.AcceptsStabilize);

            float startY = platform.PlannedPosition.y;
            int brakeSteps = 0;
            platform.Stabilize(4f);
            while (platform.CurrentSpeed > 0.01f && brakeSteps < 100)
            {
                yield return Steps(1);
                brakeSteps++;
            }

            float brakeTime = brakeSteps * PhysicsStep;
            float brakeDistance = platform.PlannedPosition.y - startY;
            Assert.LessOrEqual(brakeTime, 0.2f, "The brake is very short.");
            Assert.AreEqual(FastSpeed * platform.Stability.settleDuration * 0.5f, brakeDistance, 0.3f, "It stops a little ahead of the point of the ability.");

            float stoppedY = platform.PlannedPosition.y;
            yield return Steps(30);
            Assert.AreEqual(stoppedY, platform.PlannedPosition.y, 1e-4f, "It stays where it stopped.");
            Assert.AreEqual(StabilityState.Stable, platform.State);
        }

        [UnityTest]
        public IEnumerator TheStoppedPlatformLastsItsOwnTimeAndStartsAgainFromTheSamePointAccelerating()
        {
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 10f, 0f), new[] { new Vector2(0f, 60f) });
            yield return Steps(10);
            platform.Stabilize(99f);
            yield return StepsUntilTrue(() => platform.State == StabilityState.Stable, 50);

            float stoppedY = platform.PlannedPosition.y;
            int stableSteps = 0;
            while (platform.State == StabilityState.Stable && stableSteps < 400)
            {
                yield return Steps(1);
                stableSteps++;
            }

            Assert.AreEqual(3f, stableSteps * PhysicsStep, 0.1f, "The own duration replaces the time of the ability.");
            Assert.AreEqual(stoppedY, platform.PlannedPosition.y, 0.05f, "It starts again from the same point.");

            int restartSteps = 0;
            float previousSpeed = 0f;
            bool neverFaster = true;
            while (platform.CurrentSpeed < FastSpeed - 0.1f && restartSteps < 200)
            {
                yield return Steps(1);
                restartSteps++;
                neverFaster &= platform.CurrentSpeed >= previousSpeed - 1e-3f;
                previousSpeed = platform.CurrentSpeed;
            }

            Assert.AreEqual(0.8f, restartSteps * PhysicsStep, 0.1f, "It is at full speed again in 0.8 seconds.");
            Assert.IsTrue(neverFaster, "It accelerates gradually.");
            Assert.Greater(platform.PlannedPosition.y, stoppedY, "It goes on in the same direction.");
        }

        [UnityTest]
        public IEnumerator ThereIsNoPauseOrSlowdownAtTheEndsOfThePath()
        {
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 10f, 0f), new[] { new Vector2(0f, 14f) });
            float reachedTop = 0f;
            int steps = 0;
            bool wentUp = false;
            while (steps < 400)
            {
                yield return Steps(1);
                steps++;
                wentUp |= platform.PlannedPosition.y > 23.9f;
                if (wentUp && platform.PlannedPosition.y < 10.05f)
                {
                    reachedTop = steps * PhysicsStep;
                    break;
                }
            }

            Assert.AreEqual(2f, reachedTop, 0.1f, "A round trip of 28 units at 14 units per second takes 2 seconds.");
        }

        // The grip

        [UnityTest]
        public IEnumerator AboveTheGripSpeedTheCharacterIsNotCarriedAndSlidesOffAndFalls()
        {
            Box(new Vector3(0f, -60f, 0f), new Vector3(200f, 2f, 8f));
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 0f, 0f), new[] { new Vector2(30f, 0f) });
            SetField(platform, "stoppable", false);
            CreatePersonalityPlayer(new Vector3(2f, 1.5f, 0f), perfectionist);

            float worstHeight = 0f;
            bool everGrounded = false;
            for (int step = 0; step < 150; step++)
            {
                yield return Steps(1);
                everGrounded |= motor.IsGrounded;
                worstHeight = Mathf.Min(worstHeight, FeetHeight());
            }

            Assert.IsFalse(everGrounded, "A platform faster than the grip speed is not ground.");
            Assert.IsNull(motor.Platform);
            Assert.Less(worstHeight, -3f, "The character slides off and falls.");
        }

        [UnityTest]
        public IEnumerator BelowTheGripSpeedTheCharacterIsCarriedAsBefore()
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), PlatformSize, new[] { new Vector2(20f, 0f) }, GripSpeed - 1f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            float startX = body.position.x;
            yield return Steps(50);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreSame(platform, motor.Platform);
            Assert.AreEqual((GripSpeed - 1f) * 1f, body.position.x - startX, 0.4f);
        }

        [UnityTest]
        public IEnumerator AJumpFromAFastPlatformDoesNotWorkNotEvenWithTheCoyoteTime()
        {
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 0f, 0f), new[] { new Vector2(0f, 40f) });
            SetField(platform, "stoppable", false);
            CreatePersonalityPlayer(new Vector3(0f, 4f, 0f), perfectionist);

            // The platform rises under the falling character. Jump is held on every step of the contact.
            float highestRise = 0f;
            for (int step = 0; step < 80; step++)
            {
                Button(true);
                yield return Steps(1);
                Button(false);
                yield return Steps(1);
                Assert.IsFalse(motor.IsGrounded);
                highestRise = Mathf.Max(highestRise, motor.Velocity.y);
            }

            Assert.Less(highestRise, 1f, "No jump starts from a platform that is too fast, even right after the contact.");
        }

        [UnityTest]
        public IEnumerator LandingOnAFastPlatformRestoresNoAbility()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return Settle();

            Button(true);
            yield return Steps(21);
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return Steps(2);
            Button(false);
            var abilities = player.GetComponent<CharacterAbilities>();
            Assert.IsFalse(abilities.CanDoubleJump, "The double jump is spent.");

            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 3f, 0f), new[] { new Vector2(30f, 0f) });
            SetField(platform, "stoppable", false);
            motor.Teleport(new Vector3(2f, 5f, 0f));
            yield return Steps(12);

            Assert.IsFalse(motor.IsGrounded);
            Assert.IsFalse(abilities.CanDoubleJump, "Nothing is restored by a platform that is too fast.");
        }

        // The trail

        [UnityTest]
        public IEnumerator TheTrailShowsOnlyWhileTheStoppablePlatformIsTooFastAndItsColorsAreCold()
        {
            MovingPlatform platform = BuildFastPlatform(new Vector3(0f, 10f, 0f), new[] { new Vector2(0f, 40f) });
            var trail = platform.GetComponentInChildren<FastPlatformTrail>();
            yield return Steps(10);
            Assert.IsTrue(trail.IsShowing);

            platform.Stabilize(4f);
            yield return Steps(20);
            Assert.IsFalse(trail.IsShowing, "The trail goes away when the platform is stopped.");

            Color.RGBToHSV(trail.Color, out float hue, out _, out _);
            Assert.That(hue, Is.InRange(0.45f, 0.75f), "The trail is cyan or blue, never orange.");
            Assert.GreaterOrEqual(trail.Color.b, trail.Color.r);
        }

        // Running into the character

        [UnityTest]
        public IEnumerator AFastPlatformThatRunsIntoTheCharacterPushesItWithoutThrowingItFar()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            MovingPlatform platform = BuildFastPlatform(new Vector3(-10f, 1.5f, 0f), new[] { new Vector2(20f, 0f) });
            SetField(platform, "stoppable", false);

            float highestSpeed = 0f;
            float farthest = 0f;
            for (int step = 0; step < 150; step++)
            {
                yield return Steps(1);
                highestSpeed = Mathf.Max(highestSpeed, motor.Velocity.magnitude);
                farthest = Mathf.Max(farthest, Mathf.Abs(body.position.x));
            }

            Assert.LessOrEqual(highestSpeed, parameters.maxRunSpeed + 0.5f, "The push moves the character but gives it no speed.");
            Assert.LessOrEqual(farthest, 10f + PlatformSize.x * 0.5f + 1f, "It is pushed along the platform, not thrown beyond the end of its path.");
        }

        // Helpers

        private MovingPlatform BuildFastPlatform(Vector3 center, Vector2[] points)
        {
            var platformObject = new GameObject("TestFastPlatform");
            platformObject.SetActive(false);
            platformObject.transform.position = center;
            platformObject.AddComponent<BoxCollider>().size = PlatformSize;

            var trailObject = new GameObject("Trail");
            trailObject.transform.SetParent(platformObject.transform, false);
            var trailRenderer = trailObject.AddComponent<TrailRenderer>();

            var platform = platformObject.AddComponent<MovingPlatform>();
            SetField(platform, "points", points);
            SetField(platform, "speed", FastSpeed);
            SetField(platform, "pauseAtPoints", 0f);
            SetField(platform, "gripSpeed", GripSpeed);
            SetField(platform, "stoppable", true);
            platform.Stability.settleDuration = 0.15f;
            platform.Stability.destabilizeDuration = 0.8f;
            platform.Stability.ownDuration = 3f;

            var trail = platformObject.AddComponent<FastPlatformTrail>();
            SetField(trail, "platform", platform);
            SetField(trail, "trail", trailRenderer);

            platformObject.SetActive(true);
            created.Add(platformObject);
            return platform;
        }

        private IEnumerator StepsUntilTrue(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames && !condition(); frame++)
            {
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
