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
        public void ProtectorIsHeavierThanChildButJumpsToItsDesignedHeight()
        {
            MovementParams child = Load("Child").movementParams;
            MovementParams protector = Load("Protector").movementParams;

            Assert.Greater(protector.Gravity, child.Gravity);
            Assert.Greater(protector.Gravity * protector.fallGravityMultiplier, child.Gravity * child.fallGravityMultiplier);
            Assert.AreEqual(1.8f, protector.jumpHeight, 1e-4f);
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
