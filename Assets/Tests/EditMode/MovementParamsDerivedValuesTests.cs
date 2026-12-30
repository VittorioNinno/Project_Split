using NUnit.Framework;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks the derived values shown in the MovementParams Inspector.
    public class MovementParamsDerivedValuesTests
    {
        private MovementParams parameters;

        [SetUp]
        public void SetUp()
        {
            parameters = ScriptableObject.CreateInstance<MovementParams>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(parameters);
        }

        [Test]
        public void GravityAndLaunchSpeedFollowTheJumpSettings()
        {
            parameters.jumpHeight = 2f;
            parameters.timeToJumpApex = 0.5f;

            Assert.AreEqual(16f, parameters.Gravity, 1e-4f);
            Assert.AreEqual(8f, parameters.JumpVelocity, 1e-4f);
        }

        [Test]
        public void FullJumpReachesTheConfiguredHeight()
        {
            Assert.AreEqual(parameters.jumpHeight, parameters.FullJump.Height, 0.03f);
        }

        [Test]
        public void FullJumpStillHappensWithoutCoyoteTimeOrJumpBuffer()
        {
            parameters.coyoteTime = 0f;
            parameters.jumpBufferTime = 0f;

            Assert.AreEqual(parameters.jumpHeight, parameters.FullJump.Height, 0.03f);
        }

        [Test]
        public void ShortJumpReachesTheMinimumHeight()
        {
            Assert.AreEqual(parameters.minJumpHeight, parameters.ShortJump.Height, 0.03f);
        }

        [Test]
        public void ApexIsReachedAboutWhenConfigured()
        {
            Assert.AreEqual(parameters.timeToJumpApex, parameters.FullJump.TimeToApex, 0.03f);
        }

        [Test]
        public void JumpDistanceMatchesSpeedTimesAirTime()
        {
            JumpPrediction jump = parameters.FullJump;
            Assert.AreEqual(parameters.maxRunSpeed * jump.Duration, jump.Distance, 0.01f);
        }

        [Test]
        public void FallIsShorterThanTheRise()
        {
            JumpPrediction jump = parameters.FullJump;
            Assert.Less(jump.FallTime, jump.TimeToApex);
        }
    }
}
