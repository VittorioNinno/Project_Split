using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks the personality assets of the project.
    public class PersonalityDefinitionTests
    {
        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>(PersonalityAssets.PersonalitiesFolder + "/" + personalityName + ".asset");
        }

        [Test]
        public void TheThreeAssetsExistWithTheirOwnMovement()
        {
            PersonalityDefinition perfectionist = Load("Perfectionist");
            PersonalityDefinition child = Load("Child");
            PersonalityDefinition protector = Load("Protector");

            Assert.IsNotNull(perfectionist);
            Assert.IsNotNull(child);
            Assert.IsNotNull(protector);

            Assert.IsNotNull(perfectionist.movementParams);
            Assert.AreNotSame(perfectionist.movementParams, child.movementParams);
            Assert.AreNotSame(child.movementParams, protector.movementParams);
            Assert.AreNotSame(perfectionist.movementParams, protector.movementParams);
        }

        [Test]
        public void ChildIsSmallerAndProtectorIsLarger()
        {
            PersonalityDefinition perfectionist = Load("Perfectionist");
            PersonalityDefinition child = Load("Child");
            PersonalityDefinition protector = Load("Protector");

            Assert.Less(child.capsuleHeight, perfectionist.capsuleHeight);
            Assert.Less(child.capsuleRadius, perfectionist.capsuleRadius);
            Assert.Greater(protector.capsuleHeight, perfectionist.capsuleHeight);
            Assert.Greater(protector.capsuleRadius, perfectionist.capsuleRadius);
        }

        [Test]
        public void ChildIsFasterAndProtectorIsSlower()
        {
            MovementParams perfectionist = Load("Perfectionist").movementParams;
            MovementParams child = Load("Child").movementParams;
            MovementParams protector = Load("Protector").movementParams;

            Assert.Greater(child.maxRunSpeed, perfectionist.maxRunSpeed);
            Assert.Greater(child.groundAcceleration, perfectionist.groundAcceleration);
            Assert.Greater(child.jumpHeight, perfectionist.jumpHeight);

            Assert.Less(protector.maxRunSpeed, perfectionist.maxRunSpeed);
            Assert.Less(protector.groundAcceleration, perfectionist.groundAcceleration);
            Assert.Less(protector.jumpHeight, perfectionist.jumpHeight);
            Assert.Greater(protector.fallGravityMultiplier, perfectionist.fallGravityMultiplier);
        }

        [Test]
        public void TopSpeedsStayWithinTenPercentOfPerfectionistAndTheDifferenceIsInTheControl()
        {
            MovementParams perfectionist = Load("Perfectionist").movementParams;
            MovementParams child = Load("Child").movementParams;
            MovementParams protector = Load("Protector").movementParams;

            Assert.LessOrEqual(child.maxRunSpeed, perfectionist.maxRunSpeed * 1.1f + 1e-4f);
            Assert.GreaterOrEqual(protector.maxRunSpeed, perfectionist.maxRunSpeed * 0.9f - 1e-4f);

            Assert.Greater(child.groundAcceleration, perfectionist.groundAcceleration);
            Assert.Greater(child.groundDeceleration, perfectionist.groundDeceleration);
            Assert.Greater(child.airAcceleration, perfectionist.airAcceleration);
            Assert.Greater(child.airDeceleration, perfectionist.airDeceleration);

            Assert.Less(protector.groundAcceleration, perfectionist.groundAcceleration);
            Assert.Less(protector.groundDeceleration, perfectionist.groundDeceleration);
            Assert.Less(protector.airAcceleration, perfectionist.airAcceleration);
            Assert.Less(protector.airDeceleration, perfectionist.airDeceleration);
        }

        [Test]
        public void ChildReachesTwentyUnitsFirstAndProtectorLastFromStanding()
        {
            float perfectionist = TimeToRun(Load("Perfectionist").movementParams, 20f);
            float child = TimeToRun(Load("Child").movementParams, 20f);
            float protector = TimeToRun(Load("Protector").movementParams, 20f);

            Assert.Less(child, perfectionist);
            Assert.Less(perfectionist, protector);
            Assert.Less(protector, perfectionist * 1.2f, "The slow start must not turn into a much slower run.");
        }

        private static float TimeToRun(MovementParams movement, float distance)
        {
            float speed = 0f;
            float covered = 0f;
            float time = 0f;
            const float step = 0.02f;

            while (covered < distance)
            {
                speed = RunController.CalculateSpeed(movement, speed, 1f, true, step);
                covered += speed * step;
                time += step;
            }

            return time;
        }

        [Test]
        public void ProtectorIsHeavierThanChildButJumpsToItsDesignedHeight()
        {
            MovementParams child = Load("Child").movementParams;
            MovementParams protector = Load("Protector").movementParams;

            Assert.Greater(protector.Gravity, child.Gravity);
            Assert.Greater(protector.Gravity * protector.fallGravityMultiplier, child.Gravity * child.fallGravityMultiplier);
            Assert.AreEqual(1.8f, protector.jumpHeight, 1e-4f);
        }

        [TestCase("Perfectionist")]
        [TestCase("Child")]
        [TestCase("Protector")]
        public void HoldingLongerNeverGivesALowerJumpAndTheHeightHasNoSteps(string personalityName)
        {
            MovementParams movement = Load(personalityName).movementParams;
            float step = Time.fixedDeltaTime;
            float previous = JumpTrajectory.Simulate(movement, 0f, 0f, step).Height;
            float biggestStep = 0.84f * movement.JumpVelocity * step + 0.05f;

            Assert.AreEqual(movement.minJumpHeight, previous, 0.03f, "The shortest tap must reach the minimum height.");

            for (float hold = step; hold <= 1.2f; hold += step)
            {
                float height = JumpTrajectory.Simulate(movement, hold, 0f, step).Height;

                Assert.GreaterOrEqual(height, previous - 1e-3f, "Held " + hold + " s: the jump got lower.");
                Assert.LessOrEqual(height - previous, biggestStep, "Held " + hold + " s: the height jumped.");
                previous = height;
            }

            Assert.AreEqual(movement.jumpHeight, previous, 0.05f);
        }

        [Test]
        public void ProtectorTapIsTheShortestItCanBe()
        {
            MovementParams movement = Load("Protector").movementParams;

            JumpPrediction tap = JumpTrajectory.Simulate(movement, 0.1f, 0f, Time.fixedDeltaTime);
            JumpPrediction fullJump = JumpTrajectory.Simulate(movement, true, 0f, Time.fixedDeltaTime);

            Assert.Less(tap.Height, fullJump.Height);
        }

        [Test]
        public void EachPersonalityHasItsOwnAbilities()
        {
            AbilityDefinition[] perfectionistAbilities = Load("Perfectionist").abilities;
            Assert.AreEqual(1, perfectionistAbilities.Length);
            Assert.IsInstanceOf<StabilizeAbility>(perfectionistAbilities[0]);

            AbilityDefinition[] protectorAbilities = Load("Protector").abilities;
            Assert.AreEqual(1, protectorAbilities.Length);
            Assert.IsInstanceOf<DashAbility>(protectorAbilities[0]);

            AbilityDefinition[] childAbilities = Load("Child").abilities;
            Assert.AreEqual(2, childAbilities.Length);
            Assert.IsInstanceOf<DoubleJumpAbility>(childAbilities[0]);
            Assert.IsInstanceOf<WallJumpAbility>(childAbilities[1]);
        }

        [Test]
        public void PerfectionistStabilizeStartsWithTheAgreedValues()
        {
            var stabilize = (StabilizeAbility)Load("Perfectionist").abilities[0];

            Assert.AreEqual(6f, stabilize.radius, 1e-4f);
            Assert.AreEqual(4f, stabilize.duration, 1e-4f);
            Assert.AreEqual(1f, stabilize.cooldown, 1e-4f);
        }

        [Test]
        public void ChildAbilitiesStartWithTheAgreedValues()
        {
            var doubleJump = (DoubleJumpAbility)Load("Child").abilities[0];
            var wallJump = (WallJumpAbility)Load("Child").abilities[1];

            Assert.AreEqual(2.2f, doubleJump.jumpHeight, 1e-4f);
            Assert.AreEqual(8f, wallJump.pushSpeed, 1e-4f);
            Assert.AreEqual(2.4f, wallJump.jumpHeight, 1e-4f);
            Assert.AreEqual(0.2f, wallJump.controlLockTime, 1e-4f);
            Assert.AreEqual(3f, wallJump.slideSpeed, 1e-4f);
            Assert.AreEqual(0.1f, wallJump.coyoteTime, 1e-4f);
            Assert.AreEqual(15f, wallJump.maxWallAngle, 1e-4f);
        }

        [Test]
        public void TheAbilityArcsStartAtTheRightPlaces()
        {
            MovementParams movement = Load("Child").movementParams;
            var doubleJump = (DoubleJumpAbility)Load("Child").abilities[0];
            var wallJump = (WallJumpAbility)Load("Child").abilities[1];
            var path = new System.Collections.Generic.List<Vector2>();

            AbilityTrajectory.SimulateDoubleJump(movement, doubleJump, Time.fixedDeltaTime, path);
            float apex = 0f;
            foreach (Vector2 point in path)
            {
                apex = Mathf.Max(apex, point.y);
            }

            Assert.AreEqual(movement.jumpHeight + doubleJump.jumpHeight, apex, 0.15f);

            AbilityTrajectory.SimulateWallJump(movement, wallJump, Time.fixedDeltaTime, path);
            apex = 0f;
            foreach (Vector2 point in path)
            {
                apex = Mathf.Max(apex, point.y);
            }

            Assert.AreEqual(wallJump.jumpHeight, apex, 0.15f);
            Assert.Greater(path[path.Count - 1].x, 0f);
        }

        [Test]
        public void ProtectorDashStartsWithTheAgreedValues()
        {
            var dash = (DashAbility)Load("Protector").abilities[0];

            Assert.AreEqual(18f, dash.speed, 1e-4f);
            Assert.AreEqual(0.22f, dash.duration, 1e-4f);
            Assert.AreEqual(0.4f, dash.cooldown, 1e-4f);
            Assert.AreEqual(40f, dash.exitDecelerationOnGround, 1e-4f);
            Assert.AreEqual(12f, dash.exitDecelerationInAir, 1e-4f);
        }

        [Test]
        public void ThePersonalitiesHaveDistinctColors()
        {
            Assert.AreNotEqual(Load("Perfectionist").color, Load("Child").color);
            Assert.AreNotEqual(Load("Child").color, Load("Protector").color);
            Assert.AreNotEqual(Load("Perfectionist").color, Load("Protector").color);
        }

        [Test]
        public void TheCapsuleIsNeverShorterThanItsDiameter()
        {
            var definition = ScriptableObject.CreateInstance<PersonalityDefinition>();

            // Changing the values through the serialized object runs the validation, like the Inspector does.
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("capsuleRadius").floatValue = 0.8f;
            serialized.FindProperty("capsuleHeight").floatValue = 1f;
            serialized.ApplyModifiedProperties();

            Assert.GreaterOrEqual(definition.capsuleHeight, 1.6f);
            Object.DestroyImmediate(definition);
        }
    }
}
