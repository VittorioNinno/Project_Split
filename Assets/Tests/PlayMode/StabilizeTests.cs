using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the Stabilize ability and for the unstable platforms.
    public class StabilizeTests : PersonalityTestFixture
    {
        private static readonly Vector3 PlatformSize = new Vector3(6f, 0.5f, 8f);

        private StabilizeAbility stabilize;
        private DashAbility dash;

        [SetUp]
        public void CreateStabilize()
        {
            stabilize = ScriptableObject.CreateInstance<StabilizeAbility>();
            stabilize.radius = 6f;
            stabilize.duration = 2f;
            stabilize.cooldown = 1f;
            stabilize.waveDuration = 0.35f;
            createdAssets.Add(stabilize);

            dash = ScriptableObject.CreateInstance<DashAbility>();
            createdAssets.Add(dash);

            perfectionist.abilities = new AbilityDefinition[] { stabilize };
            protector.abilities = new AbilityDefinition[] { dash };
        }

        // The ability button

        [UnityTest]
        public IEnumerator TheAbilityButtonUsesTheAbilityOfTheActivePersonality()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            int stabilizeCount = 0;
            personalityBody.GetComponent<CharacterAbilities>().StabilizeUsed += _ => stabilizeCount++;

            yield return PressAbility();
            Assert.AreEqual(1, stabilizeCount, "Perfectionist stabilizes");
            Assert.IsFalse(motor.GetComponent<CharacterAbilities>().IsDashing, "and does not dash");

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));
            yield return PressAbility();
            Assert.AreEqual(1, stabilizeCount, "Protector does not stabilize");
            Assert.IsTrue(motor.GetComponent<CharacterAbilities>().IsDashing, "Protector dashes");
        }

        // What it reaches

        [UnityTest]
        public IEnumerator StabilizeReachesThePlatformsInRangeAndLeavesTheOthers([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            UnstablePlatform near = BuildUnstablePlatform(new Vector3(-4f, 1.05f, 0f), PlatformSize, 0.2f);
            UnstablePlatform far = BuildUnstablePlatform(new Vector3(12f, 1.05f, 0f), PlatformSize, 0.2f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();
            yield return Steps(5);

            Assert.AreNotEqual(UnstablePlatform.StabilityState.Unstable, near.State);
            Assert.AreEqual(UnstablePlatform.StabilityState.Unstable, far.State);
        }

        [UnityTest]
        public IEnumerator TheDistanceIsMeasuredToTheNearestPointOfThePlatform([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();

            // The centers are 8 and 10 units away, the nearest points 5 and 7.
            UnstablePlatform inside = BuildUnstablePlatform(new Vector3(8f, 1.05f, 0f), PlatformSize, 0.2f);
            UnstablePlatform outside = BuildUnstablePlatform(new Vector3(-10f, 1.05f, 0f), PlatformSize, 0.2f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();
            yield return Steps(5);

            Assert.AreNotEqual(UnstablePlatform.StabilityState.Unstable, inside.State, "the nearest point is in range");
            Assert.AreEqual(UnstablePlatform.StabilityState.Unstable, outside.State, "the nearest point is out of range");
        }

        [UnityTest]
        public IEnumerator StabilizeWorksInTheAir()
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(0f, 6f, 0f), PlatformSize, 0.2f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            Button(true);
            yield return StepsUntil(() => !motor.IsGrounded, 10);
            yield return PressAbility();
            yield return Steps(3);

            Assert.IsFalse(motor.IsGrounded);
            Assert.AreNotEqual(UnstablePlatform.StabilityState.Unstable, platform.State);
        }

        // The wave

        [UnityTest]
        public IEnumerator TheWaveGrowsToTheRealRadius([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();
            Assert.IsTrue(stabilizeWave.IsPlaying);

            float previous = 0f;
            for (int frame = 0; frame < 120 && stabilizeWave.IsPlaying; frame++)
            {
                Assert.GreaterOrEqual(stabilizeWave.CurrentRadius, previous, "the ring only grows");
                previous = stabilizeWave.CurrentRadius;
                yield return null;
            }

            Assert.AreEqual(stabilize.radius, stabilizeWave.CurrentRadius, 0.01f);
            Assert.IsFalse(stabilizeWave.IsPlaying);
        }

        [UnityTest]
        public IEnumerator UsingTheAbilityWithNothingNearShowsTheWaveAndStartsTheWait()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return PressAbility();

            Assert.AreEqual(0, stabilizeEmitter.LastCount);
            Assert.IsTrue(stabilizeWave.IsPlaying, "the wave is shown");
            Assert.Greater(motor.GetComponent<CharacterAbilities>().Stabilize.CooldownLeft, 0f, "and the wait has started");
        }

        // Time

        [UnityTest]
        public IEnumerator TheWaitBetweenTwoUsesIsRespected()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            int uses = 0;
            motor.GetComponent<CharacterAbilities>().StabilizeUsed += _ => uses++;

            yield return PressAbility();
            yield return Steps(10);
            yield return PressAbility();
            Assert.AreEqual(1, uses, "a second press inside the wait does nothing");

            yield return Steps(60);
            yield return PressAbility();
            Assert.AreEqual(2, uses, "after the wait it works again");
        }

        [UnityTest]
        public IEnumerator TheStableTimeStartsWhenThePlatformArrivesAndThenEnds([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();
            yield return StepsUntil(() => platform.State == UnstablePlatform.StabilityState.Stable, 200);
            Assert.AreEqual(UnstablePlatform.StabilityState.Stable, platform.State);
            Assert.AreEqual(stabilize.duration, platform.StableTimeLeft, 0.05f, "the time starts when it arrives");

            yield return Steps(75);
            Assert.AreEqual(UnstablePlatform.StabilityState.Stable, platform.State, "still stable after 1.5 s");

            yield return Steps(40);
            Assert.AreNotEqual(UnstablePlatform.StabilityState.Stable, platform.State, "over after 2.3 s");
        }

        [UnityTest]
        public IEnumerator UsingItAgainOnAStablePlatformRenewsTheTime()
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return PressAbility();
            yield return StepsUntil(() => platform.State == UnstablePlatform.StabilityState.Stable, 200);
            yield return Steps(60);
            float before = platform.StableTimeLeft;
            Assert.Less(before, stabilize.duration - 0.8f);

            yield return PressAbility();
            yield return Steps(2);

            Assert.Greater(platform.StableTimeLeft, stabilize.duration - 0.2f);
        }

        [UnityTest]
        public IEnumerator TheEffectGoesOnAfterSwitchingPersonalityAndWalkingAway()
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return PressAbility();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Stick(-1f);
            yield return Steps(40);
            Assert.Less(body.position.x, -4f);

            Assert.AreEqual(UnstablePlatform.StabilityState.Stable, platform.State);
            Assert.AreEqual(platform.OrderedPosition.x, platform.Body.position.x, 0.01f);
        }

        // The platform

        [UnityTest]
        public IEnumerator TheSwayIsIrregularButAlwaysTheSame([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            UnstablePlatform first = BuildUnstablePlatform(new Vector3(0f, 20f, 0f), PlatformSize, 0.6f, 0f, 7);
            UnstablePlatform same = BuildUnstablePlatform(new Vector3(30f, 20f, 0f), PlatformSize, 0.6f, 0f, 7);
            UnstablePlatform other = BuildUnstablePlatform(new Vector3(60f, 20f, 0f), PlatformSize, 0.6f, 0f, 8);
            SetFramesPerSecond(framesPerSecond);

            float largestDifference = 0f;
            float largestSeedDifference = 0f;
            float highest = 0f;
            float lowest = 0f;

            for (int step = 0; step < 300; step++)
            {
                yield return Steps(1);
                Vector2 a = (Vector2)first.Body.position - new Vector2(0f, 20f);
                Vector2 b = (Vector2)same.Body.position - new Vector2(30f, 20f);
                Vector2 c = (Vector2)other.Body.position - new Vector2(60f, 20f);

                largestDifference = Mathf.Max(largestDifference, (a - b).magnitude);
                largestSeedDifference = Mathf.Max(largestSeedDifference, (a - c).magnitude);
                highest = Mathf.Max(highest, a.x);
                lowest = Mathf.Min(lowest, a.x);
            }

            Assert.Less(largestDifference, 0.001f, "the same seed gives the same sway");
            Assert.Greater(largestSeedDifference, 0.1f, "another seed gives another sway");
            Assert.Greater(highest - lowest, 0.3f, "the platform sways");
            Assert.LessOrEqual(highest, 0.6f + 0.001f, "within the amplitude");
        }

        [UnityTest]
        public IEnumerator AStabilizedPlatformSettlesSmoothlyAndStaysStill([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.6f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();

            Vector2 previous = platform.Body.position;
            float largestStep = 0f;
            for (int step = 0; step < 40; step++)
            {
                yield return Steps(1);
                largestStep = Mathf.Max(largestStep, ((Vector2)platform.Body.position - previous).magnitude);
                previous = platform.Body.position;
            }

            Assert.Less(largestStep, 0.1f, "it never jumps");
            yield return StepsUntil(() => platform.State == UnstablePlatform.StabilityState.Stable, 100);

            Vector2 ordered = platform.OrderedPosition;
            for (int step = 0; step < 50; step++)
            {
                yield return Steps(1);
                Assert.AreEqual(0f, ((Vector2)platform.Body.position - ordered).magnitude, 0.001f, "it is at the ordered position and still");
            }
        }

        [UnityTest]
        public IEnumerator TheSwayGrowsBackFromZeroWithoutThrowingTheCharacter([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(0f, -0.25f, 0f), PlatformSize, 0.6f);
            stabilize.duration = 0.5f;
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            yield return PressAbility();
            yield return StepsUntil(() => platform.State == UnstablePlatform.StabilityState.Destabilizing, 200);
            Assert.AreEqual(UnstablePlatform.StabilityState.Destabilizing, platform.State);
            Assert.AreEqual(0f, platform.Instability, 0.05f, "the sway starts from zero");

            float previousStrength = platform.Instability;
            Vector2 previousOffset = (Vector2)body.position - (Vector2)platform.Body.position;
            for (int step = 0; step < 60; step++)
            {
                yield return Steps(1);
                Assert.GreaterOrEqual(platform.Instability, previousStrength - 0.0001f, "the sway only grows");
                Assert.IsTrue(motor.IsGrounded, "step " + step + ": the character is not thrown");

                Vector2 offset = (Vector2)body.position - (Vector2)platform.Body.position;
                Assert.Less((offset - previousOffset).magnitude, 0.05f, "step " + step + ": the character keeps its place");
                previousStrength = platform.Instability;
                previousOffset = offset;
            }
        }

        [UnityTest]
        public IEnumerator TheEndOfTheStableTimeIsShownWithColorsAndAShake([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.4f);
            stabilize.duration = 2.5f;
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            Color unstableColor = LookColor(platform);
            yield return null;
            Assert.AreEqual(0f, platform.VisualOffset.magnitude, 1e-5f, "an unstable platform does not shake");

            yield return PressAbility();
            yield return StepsUntil(() => platform.State == UnstablePlatform.StabilityState.Stable, 200);
            yield return null;
            Color stableColor = LookColor(platform);
            Assert.IsFalse(platform.IsWarning);
            Assert.AreEqual(0f, platform.VisualOffset.magnitude, 1e-5f, "a stable platform does not shake");

            yield return StepsUntil(() => platform.IsWarning, 200);
            Assert.AreEqual(1f, platform.StableTimeLeft, 0.1f, "the warning is the last second");

            float largestShake = 0f;
            bool colorChanged = false;
            for (int frame = 0; frame < 50 && platform.IsWarning; frame++)
            {
                yield return null;
                largestShake = Mathf.Max(largestShake, platform.VisualOffset.magnitude);
                colorChanged |= (LookColor(platform) - stableColor).maxColorComponent > 0.05f || (stableColor - LookColor(platform)).maxColorComponent > 0.05f;
            }

            Assert.AreNotEqual(unstableColor, stableColor, "unstable and stable look different");
            Assert.IsTrue(colorChanged, "the warning changes the color");
            Assert.Greater(largestShake, 0.01f, "and the look shakes");
            Assert.AreEqual(platform.OrderedPosition.x, platform.Body.position.x, 0.001f, "while the platform itself stays still");
        }

        [UnityTest]
        public IEnumerator TheShakeGrowsDuringTheWarning()
        {
            Floor();
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(4f, 1.05f, 0f), PlatformSize, 0.4f);
            stabilize.duration = 2f;
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return PressAbility();
            yield return StepsUntil(() => platform.IsWarning, 300);

            float early = 0f;
            float late = 0f;
            for (int frame = 0; frame < 300 && platform.IsWarning; frame++)
            {
                yield return null;
                float shake = platform.VisualOffset.magnitude;
                if (platform.StableTimeLeft > 0.7f)
                {
                    early = Mathf.Max(early, shake);
                }
                else if (platform.StableTimeLeft > 0f && platform.StableTimeLeft < 0.3f)
                {
                    late = Mathf.Max(late, shake);
                }
            }

            Assert.Greater(late, early, "the shake grows towards the end");
        }

        [UnityTest]
        public IEnumerator TheTiltNeverGoesBeyondTheWalkableSlope()
        {
            parameters.maxSlopeAngle = 20f;
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(0f, 20f, 0f), PlatformSize, 0.3f, 45f);
            Assert.AreEqual(20f, platform.MaxTilt, 1e-4f);

            float largest = 0f;
            for (int step = 0; step < 400; step++)
            {
                yield return Steps(1);
                largest = Mathf.Max(largest, Mathf.Abs(platform.PlannedAngle));
            }

            Assert.Greater(largest, 5f, "the platform tilts");
            Assert.LessOrEqual(largest, 20f + 1e-3f, "but never more than the slope");
        }

        // Carrying

        [UnityTest]
        public IEnumerator ACharacterIsCarriedByAnUnstablePlatform([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(0f, -0.25f, 0f), PlatformSize, 0.6f, 4f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            SetFramesPerSecond(framesPerSecond);

            Vector2 first = (Vector2)body.position - (Vector2)platform.Body.position;
            float largestChange = 0f;
            for (int step = 0; step < 250; step++)
            {
                yield return Steps(1);
                Assert.IsTrue(motor.IsGrounded, "step " + step + ": the character stays on the platform");
                Vector2 offset = (Vector2)body.position - (Vector2)platform.Body.position;
                largestChange = Mathf.Max(largestChange, (offset - first).magnitude);
            }

            Assert.Less(largestChange, 0.25f, "the character keeps its place on the platform");
        }

        [UnityTest]
        public IEnumerator AnUnstablePlatformSqueezesACharacterLikeAMovingPlatform([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            Box(new Vector3(-1f, 3f, 0f), new Vector3(2f, 6f, 8f));
            Box(new Vector3(20f, -1f, 0f), new Vector3(10f, 2f, 8f));
            UnstablePlatform platform = BuildUnstablePlatform(new Vector3(2.5f, 1.5f, 0f), new Vector3(2f, 3f, 8f), 1.4f);
            SetField(platform, "speed", 4f);
            CreatePlayer(new Vector3(0.55f, 1.05f, 0f), true);
            player.GetComponent<FallRespawn>().SetRespawnPosition(new Vector3(20f, 1.05f, 0f));
            bool respawned = false;
            player.GetComponent<FallRespawn>().Respawned += () => respawned = true;
            SetFramesPerSecond(framesPerSecond);

            for (int step = 0; step < 600 && !respawned; step++)
            {
                yield return Steps(1);
            }

            Assert.IsTrue(respawned, "the character is sent to the respawn point");
        }

        // Helpers

        private IEnumerator PressAbility()
        {
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return Steps(1);
        }

        private static Color LookColor(UnstablePlatform platform)
        {
            var block = new MaterialPropertyBlock();
            platform.Visual.GetComponent<Renderer>().GetPropertyBlock(block);
            return block.GetColor("_BaseColor");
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
