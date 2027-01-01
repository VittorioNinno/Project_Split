using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the moving platforms: the path, carrying, inheriting speed, pushing and squeezing.
    public class PlatformTests : PersonalityTestFixture
    {
        private const float WallFace = 3f;
        private const float StaticX = 100f;

        private static readonly Vector3 WidePlatform = new Vector3(6f, 0.5f, 8f);
        private static readonly Vector3 LongPlatform = new Vector3(40f, 0.5f, 8f);

        private DoubleJumpAbility doubleJump;
        private WallJumpAbility wallJump;
        private DashAbility dash;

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

            dash = ScriptableObject.CreateInstance<DashAbility>();
            dash.speed = 18f;
            dash.duration = 0.2f;
            dash.cooldown = 0.5f;
            dash.exitDecelerationOnGround = 40f;
            dash.exitDecelerationInAir = 12f;
            createdAssets.Add(dash);

            child.abilities = new AbilityDefinition[] { doubleJump, wallJump };
            protector.abilities = new AbilityDefinition[] { dash };
        }

        // The path

        [UnityTest]
        public IEnumerator ThePlatformFollowsItsPointsAtItsSpeed([Values(MovingPlatform.PathMode.PingPong, MovingPlatform.PathMode.Loop)] MovingPlatform.PathMode mode)
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(4f, 0f), new Vector2(4f, 3f) }, 2f, 0f, mode);
            Vector2 start = platform.Body.position;

            yield return Steps(100);
            AssertPosition(start + new Vector2(4f, 0f), platform, "after 2 s the platform is at the first point");

            yield return Steps(75);
            AssertPosition(start + new Vector2(4f, 3f), platform, "after 3.5 s the platform is at the last point");

            yield return Steps(100);
            Vector2 expected = mode == MovingPlatform.PathMode.PingPong
                ? start + new Vector2(3f, 0f)
                : start + new Vector2(0.8f, 0.6f);
            AssertPosition(expected, platform, mode + " after 5.5 s");
        }

        [UnityTest]
        public IEnumerator ThePlatformWaitsAtEachPoint()
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(2f, 0f) }, 2f, 1f);
            Vector2 start = platform.Body.position;

            yield return Steps(25);
            AssertPosition(start, platform, "it waits 1 s at the start");

            yield return Steps(50);
            AssertPosition(start + new Vector2(1f, 0f), platform, "then it moves at 2 units per second");

            yield return Steps(50);
            AssertPosition(start + new Vector2(2f, 0f), platform, "it reaches the point");

            yield return Steps(25);
            AssertPosition(start + new Vector2(2f, 0f), platform, "and waits there");
        }

        // Carrying

        [UnityTest]
        public IEnumerator ACharacterIsCarriedSidewaysWithoutJitter([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(2f, 0f) }, 4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return AssertStaysOn(platform, 120);
        }

        [UnityTest]
        public IEnumerator ACharacterIsCarriedUpAndDownWithoutLeavingTheGround([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            // Going down at 15 units per second is faster than gravity would pull the character for a while.
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, 6f) }, 15f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return AssertStaysOn(platform, 120);
        }

        [UnityTest]
        public IEnumerator ACharacterOnASlowPlatformThatRunsAlongTheSameWayKeepsItsPlace()
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), LongPlatform, new[] { new Vector2(10f, 4f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return AssertStaysOn(platform, 150);
        }

        [UnityTest]
        public IEnumerator ThePlatformAndTheCharacterKeepTheirVisibleDistanceAt144FramesPerSecond([Values(0, 1)] int axis)
        {
            Vector2 offset = axis == 0 ? new Vector2(12f, 0f) : new Vector2(0f, 8f);
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { offset }, 5f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(144f);

            yield return null;
            Vector3 first = player.transform.position - platform.transform.position;
            float smallest = float.MaxValue;
            float largest = float.MinValue;

            for (int frame = 0; frame < 200; frame++)
            {
                yield return null;
                Vector3 visible = player.transform.position - platform.transform.position;
                float along = axis == 0 ? visible.x : visible.y;
                smallest = Mathf.Min(smallest, along);
                largest = Mathf.Max(largest, along);
                Assert.AreEqual(axis == 0 ? first.y : first.x, axis == 0 ? visible.y : visible.x, 0.002f, "The other axis must not move.");
            }

            Assert.Less(largest - smallest, 0.002f, "The visible distance must stay the same on every frame.");
        }

        // Inheriting speed

        [UnityTest]
        public IEnumerator JumpingFromAPlatformKeepsItsHorizontalSpeed()
        {
            BuildPlatform(new Vector3(0f, -0.25f, 0f), LongPlatform, new[] { new Vector2(30f, 0f) }, 4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            yield return Steps(5);

            yield return TakeOff();
            yield return Steps(1);

            Assert.AreEqual(4f, motor.Velocity.x, 0.4f, "The character must leave with the speed of the platform.");
        }

        [UnityTest]
        public IEnumerator TheInheritedSpeedFadesLikeTheDashSpeedAndTheOppositeDirectionStopsIt([Values(false, true)] bool pressOpposite)
        {
            // The platform is faster than the top speed, so the extra speed is lost gradually.
            BuildPlatform(new Vector3(0f, -0.25f, 0f), new Vector3(200f, 0.5f, 8f), new[] { new Vector2(150f, 0f) }, 12f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            yield return Steps(5);

            yield return TakeOff();
            yield return Steps(1);
            Assert.Greater(motor.Velocity.x, 11f);

            float before = motor.Velocity.x;
            if (pressOpposite)
            {
                Stick(-1f);
            }

            yield return Steps(1);
            float change = motor.Velocity.x - before;

            if (pressOpposite)
            {
                Assert.AreEqual(-parameters.airAcceleration * PhysicsStep, change, 0.01f, "The opposite direction must stop the fade at once.");
            }
            else
            {
                Assert.AreEqual(-parameters.platformSpeedDecelerationInAir * PhysicsStep, change, 0.01f, "The extra speed must fade at the air rate.");
            }
        }

        [UnityTest]
        public IEnumerator OnlyTheUpwardSpeedOfAPlatformIsInherited([Values(3f, -3f)] float platformSpeed)
        {
            yield return CompareJumps(platformSpeed, (staticSpeed, platformJumpSpeed) =>
            {
                float expected = Mathf.Max(platformSpeed, 0f);
                Assert.AreEqual(expected, platformJumpSpeed - staticSpeed, 0.15f);
            });
        }

        [UnityTest]
        public IEnumerator WalkingOffTheEdgeKeepsTheSpeedOfThePlatform()
        {
            // The platform goes right at 3 while the character walks left at 8: it leaves at 5 to the left.
            BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(60f, 0f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            Stick(-1f);
            yield return StepsUntil(() => !motor.IsGrounded, 80);
            yield return Steps(1);

            Assert.IsFalse(motor.IsGrounded);
            Assert.AreEqual(-5f, motor.Velocity.x, 0.6f);
        }

        [UnityTest]
        public IEnumerator WalkingOffARisingPlatformKeepsItsUpwardSpeed()
        {
            BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, 40f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            Stick(1f);
            yield return StepsUntil(() => !motor.IsGrounded, 80);
            yield return Steps(1);

            Assert.IsFalse(motor.IsGrounded);
            Assert.Greater(motor.Velocity.y, 1.5f, "The character must keep rising with the platform.");
        }

        [UnityTest]
        public IEnumerator JumpingDuringTheCoyoteTimeKeepsTheSpeedOfThePlatform()
        {
            Box(new Vector3(StaticX, -1f, 0f), new Vector3(8f, 2f, 8f));
            BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, 40f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            float platformJump = 0f;
            yield return WalkOffAndJump(1f, value => platformJump = value);

            motor.Teleport(new Vector3(StaticX + 1f, 1.05f, 0f));
            yield return Settle();
            float staticJump = 0f;
            yield return WalkOffAndJump(1f, value => staticJump = value);

            Assert.AreEqual(3f, platformJump - staticJump, 0.3f);
        }

        [UnityTest]
        public IEnumerator TheDoubleJumpInheritsNothing()
        {
            Floor();
            MovingPlatform platform = BuildPlatform(new Vector3(StaticX, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, 40f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return Settle();

            float staticSpeed = 0f;
            yield return JumpThenDoubleJump(value => staticSpeed = value);

            motor.Teleport(platform.Body.position + new Vector3(0f, 1.3f, 0f));
            yield return Settle();
            float platformSpeed = 0f;
            yield return JumpThenDoubleJump(value => platformSpeed = value);

            Assert.AreEqual(staticSpeed, platformSpeed, 0.05f);
        }

        [UnityTest]
        public IEnumerator TheWallJumpInheritsTheSpeedOfThePlatformWall([Values(3f, -3f)] float platformSpeed)
        {
            Floor();
            Box(new Vector3(StaticX + WallFace + 0.5f, 30f, 0f), new Vector3(1f, 60f, 8f));
            BuildPlatform(new Vector3(WallFace + 0.5f, 30f, 0f), new Vector3(1f, 60f, 8f), new[] { new Vector2(0f, platformSpeed * 10f) }, Mathf.Abs(platformSpeed));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            yield return Settle();

            float staticSpeed = 0f;
            yield return WallJumpAt(StaticX, value => staticSpeed = value);

            float platformJumpSpeed = 0f;
            yield return WallJumpAt(0f, value => platformJumpSpeed = value);

            Assert.AreEqual(Mathf.Max(platformSpeed, 0f), platformJumpSpeed - staticSpeed, 0.2f);
        }

        // Pushing and squeezing

        [UnityTest]
        public IEnumerator APlatformPushesTheCharacterSideways()
        {
            Floor();
            BuildPlatform(new Vector3(8f, 1.5f, 0f), new Vector3(2f, 3f, 8f), new[] { new Vector2(-10f, 0f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            float startX = body.position.x;
            for (int step = 0; step < 200; step++)
            {
                yield return Steps(1);
                Assert.IsFalse(IsInsideSomething(), "Step " + step + ": the character must never be inside a collider.");
            }

            Assert.Less(body.position.x, startX - 1f, "The platform must have pushed the character.");
            Assert.IsTrue(motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator APlatformThatSqueezesTheCharacterAgainstAWallSendsItToTheRespawnPoint([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            Box(new Vector3(-1f, 3f, 0f), new Vector3(2f, 6f, 8f));
            Box(new Vector3(20f, -1f, 0f), new Vector3(10f, 2f, 8f));
            BuildPlatform(new Vector3(6f, 1.5f, 0f), new Vector3(2f, 3f, 8f), new[] { new Vector2(-10f, 0f) }, 3f, 1f);
            CreatePlayer(new Vector3(0.55f, 1.05f, 0f), true);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return AssertRespawnedWithoutBeingInsideAnything(200);
        }

        [UnityTest]
        public IEnumerator APlatformThatSqueezesTheCharacterAgainstTheCeilingSendsItToTheRespawnPoint([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Box(new Vector3(20f, -1f, 0f), new Vector3(10f, 2f, 8f));
            Box(new Vector3(0f, 5f, 0f), new Vector3(10f, 4f, 8f));
            BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, 10f) }, 3f, 1f);
            CreatePlayer(new Vector3(0f, 1.05f, 0f), true);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return AssertRespawnedWithoutBeingInsideAnything(200);
        }

        [UnityTest]
        public IEnumerator ASmallNudgeFreesTheCharacterBeforeTheRespawn([Values(0f, 0.2f)] float nudgeDistance)
        {
            parameters.squeezeNudgeDistance = nudgeDistance;
            Floor();
            Box(new Vector3(-1f, 3f, 0f), new Vector3(2f, 6f, 8f));
            Box(new Vector3(20f, -1f, 0f), new Vector3(10f, 2f, 8f));
            BuildPlatform(new Vector3(6f, 0.075f, 0f), new Vector3(2f, 0.15f, 8f), new[] { new Vector2(-10f, 0f) }, 3f, 1f);
            CreatePlayer(new Vector3(0.55f, 1.05f, 0f), true);
            yield return Settle();

            bool respawned = false;
            player.GetComponent<FallRespawn>().SetRespawnPosition(new Vector3(20f, 1.05f, 0f));
            player.GetComponent<FallRespawn>().Respawned += () => respawned = true;

            for (int step = 0; step < 200; step++)
            {
                yield return Steps(1);
                Assert.IsFalse(IsInsideSomething(), "Step " + step + ": the character must never be inside a collider.");
            }

            if (nudgeDistance > 0f)
            {
                Assert.IsFalse(respawned, "The nudge must be enough to free the character.");
                Assert.Less(body.position.x, 5f, "The character stays where it was.");
            }
            else
            {
                Assert.IsTrue(respawned, "Without a nudge the character goes back to the respawn point.");
            }
        }

        // Abilities and personalities on a platform

        [UnityTest]
        public IEnumerator ADashAboveAPlatformTravelsTheSameDistanceAsOnTheGround()
        {
            Box(new Vector3(StaticX, -1f, 0f), new Vector3(60f, 2f, 8f));
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), new Vector3(60f, 0.5f, 8f), new[] { new Vector2(20f, 0f) }, 4f);
            CreatePersonalityPlayer(new Vector3(-10f, 1.4f, 0f), protector);
            yield return Settle();
            yield return Steps(5);

            float onPlatform = 0f;
            yield return DashDistance(platform, value => onPlatform = value);

            motor.Teleport(new Vector3(StaticX - 10f, 1.4f, 0f));
            yield return Settle();
            yield return Steps(40);
            float onGround = 0f;
            yield return DashDistance(null, value => onGround = value);

            Assert.AreEqual(onGround, onPlatform, 0.4f);
        }

        [UnityTest]
        public IEnumerator ADashIntoTheSideOfAPlatformStopsAtIt()
        {
            Floor();
            BuildPlatform(new Vector3(8f, 1.5f, 0f), new Vector3(2f, 3f, 8f), new[] { new Vector2(0f, 10f) }, 1f, 1000f);
            CreatePersonalityPlayer(new Vector3(0f, 1.4f, 0f), protector);
            yield return Settle();

            Stick(1f);
            AbilityButton(false);
            yield return Steps(1);
            AbilityButton(true);
            yield return Steps(40);

            float face = 7f;
            float radius = protector.capsuleRadius;
            Assert.LessOrEqual(body.position.x, face - radius + 0.001f, "The dash must not go into the platform.");
            Assert.AreEqual(0f, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator ChangingPersonalityOnAPlatformKeepsTheCharacterOnIt()
        {
            MovingPlatform platform = BuildPlatform(new Vector3(0f, -0.25f, 0f), LongPlatform, new[] { new Vector2(10f, 4f) }, 3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            foreach (PersonalityDefinition target in new[] { protector, child, perfectionist })
            {
                Assert.IsTrue(personalityBody.TrySwitchTo(target));
                yield return Steps(5);
                Assert.IsTrue(motor.IsGrounded);
                Assert.AreSame(platform, motor.Platform);

                yield return AssertStaysOn(platform, 20);
            }
        }

        // Helpers

        private void AssertPosition(Vector2 expected, MovingPlatform platform, string label)
        {
            Assert.AreEqual(expected.x, platform.Body.position.x, 0.09f, label + " (x)");
            Assert.AreEqual(expected.y, platform.Body.position.y, 0.09f, label + " (y)");
        }

        // The character must stay grounded and at the same place on the platform on every step.
        private IEnumerator AssertStaysOn(MovingPlatform platform, int steps)
        {
            Vector2 first = body.position - platform.Body.position;
            for (int step = 0; step < steps; step++)
            {
                yield return Steps(1);

                Vector2 offset = body.position - platform.Body.position;
                Assert.IsTrue(motor.IsGrounded, "Step " + step + ": the character left the platform.");
                Assert.AreEqual(first.x, offset.x, 0.005f, "Step " + step + ": the character moved sideways on the platform.");
                Assert.AreEqual(first.y, offset.y, 0.005f, "Step " + step + ": the character moved up or down on the platform.");
            }
        }

        // Presses the jump button and waits until the character is in the air.
        private IEnumerator TakeOff()
        {
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return StepsUntil(() => !motor.IsGrounded, 10);
        }

        // Jumps from a platform going at a speed and from the static floor, and reports the vertical speed of both.
        private IEnumerator CompareJumps(float platformSpeed, System.Action<float, float> report)
        {
            Box(new Vector3(StaticX, -1f, 0f), new Vector3(8f, 2f, 8f));
            BuildPlatform(new Vector3(0f, -0.25f, 0f), WidePlatform, new[] { new Vector2(0f, platformSpeed * 10f) }, Mathf.Abs(platformSpeed));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            yield return Steps(5);

            yield return TakeOff();
            yield return Steps(2);
            float platformJump = motor.Velocity.y;

            motor.Teleport(new Vector3(StaticX, 1.05f, 0f));
            yield return Settle();
            yield return TakeOff();
            yield return Steps(2);

            report(motor.Velocity.y, platformJump);
        }

        // Walks off the side of the ground, jumps at once and reports the vertical speed two steps after the jump.
        private IEnumerator WalkOffAndJump(float direction, System.Action<float> report)
        {
            Stick(direction);
            yield return StepsUntil(() => !motor.IsGrounded, 100);

            Button(false);
            yield return Steps(1);
            Button(true);
            yield return Steps(3);
            report(motor.Velocity.y);

            Button(false);
            Stick(0f);
        }

        private IEnumerator JumpThenDoubleJump(System.Action<float> report)
        {
            yield return TakeOff();
            yield return Steps(10);

            Button(false);
            yield return Steps(1);
            Button(true);
            yield return Steps(1);
            report(motor.Velocity.y);
            Button(false);
        }

        // Places the child in the air next to a wall, wall jumps, and reports the vertical speed after the jump.
        private IEnumerator WallJumpAt(float x, System.Action<float> report)
        {
            motor.Teleport(new Vector3(0f, 1.05f, 0f));
            yield return Settle();

            float half = child.capsuleHeight * 0.5f;
            motor.Teleport(new Vector3(x + WallFace - child.capsuleRadius - 0.03f, 12f + half + 0.03f, 0f));
            Stick(0f);
            Button(false);
            yield return Steps(2);

            Button(true);
            yield return Steps(1);
            report(motor.Velocity.y);
            Button(false);
        }

        // Dashes and reports how far the character moved, relative to the platform when there is one.
        private IEnumerator DashDistance(MovingPlatform reference, System.Action<float> report)
        {
            float start = RelativeX(reference);
            Stick(1f);
            AbilityButton(false);
            yield return Steps(1);
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return Steps(20);

            report(RelativeX(reference) - start);
            Stick(0f);
        }

        private float RelativeX(MovingPlatform reference)
        {
            return body.position.x - (reference != null ? reference.Body.position.x : 0f);
        }

        private IEnumerator AssertRespawnedWithoutBeingInsideAnything(int maxSteps)
        {
            bool respawned = false;
            var respawn = player.GetComponent<FallRespawn>();
            respawn.SetRespawnPosition(new Vector3(20f, 1.05f, 0f));
            respawn.Respawned += () => respawned = true;

            for (int step = 0; step < maxSteps && !respawned; step++)
            {
                yield return Steps(1);
                Assert.IsFalse(IsInsideSomething(), "Step " + step + ": the character must never be inside a collider.");
            }

            Assert.IsTrue(respawned, "The character must go back to the respawn point.");
            Assert.AreEqual(20f, body.position.x, 0.5f);

            yield return Steps(5);
            Assert.IsFalse(IsInsideSomething());
            Assert.IsTrue(motor.IsGrounded);
        }

        // True when the character capsule overlaps any collider but its own.
        private bool IsInsideSomething()
        {
            var capsule = player.GetComponent<CapsuleCollider>();
            CapsuleCaster.GetCapsulePoints(capsule, player.transform.position, out Vector3 bottom, out Vector3 top, out float radius);

            foreach (Collider other in Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (other.attachedRigidbody != body)
                {
                    return true;
                }
            }

            return false;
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
