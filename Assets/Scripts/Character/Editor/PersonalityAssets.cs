using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Finds or creates the three personality assets and their movement parameters.
    public static class PersonalityAssets
    {
        public const string PersonalitiesFolder = "Assets/Data/Personalities";
        public const string AbilitiesFolder = "Assets/Data/Abilities";

        private const string DataFolder = "Assets/Data";

        // Returns the personalities in cycling order: Perfectionist, Child, Protector.
        public static PersonalityDefinition[] FindOrCreateAll()
        {
            EnsureFolder();

            PersonalityDefinition perfectionist = FindOrCreate("Perfectionist", new Color(0.25f, 0.55f, 1f), 2f, 0.5f, ConfigurePerfectionist);
            AssignPerfectionistAbilities(perfectionist);
            PersonalityDefinition child = FindOrCreate("Child", new Color(1f, 0.8f, 0.2f), 1.2f, 0.35f, ConfigureChild);
            AssignChildAbilities(child);
            PersonalityDefinition protector = FindOrCreate("Protector", new Color(0.9f, 0.3f, 0.3f), 2.6f, 0.7f, ConfigureProtector);

            AssignProtectorAbilities(protector);

            return new[] { perfectionist, child, protector };
        }

        private static PersonalityDefinition FindOrCreate(string personalityName, Color color, float height, float radius, System.Action<MovementParams> configure)
        {
            string path = PersonalitiesFolder + "/" + personalityName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<PersonalityDefinition>(path);
            if (existing != null)
            {
                return existing;
            }

            var definition = ScriptableObject.CreateInstance<PersonalityDefinition>();
            definition.personalityName = personalityName;
            definition.color = color;
            definition.capsuleHeight = height;
            definition.capsuleRadius = radius;
            definition.movementParams = FindOrCreateMovement(personalityName, configure);
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        // Child can jump once more in the air and jump away from walls.
        private static void AssignChildAbilities(PersonalityDefinition child)
        {
            var doubleJump = FindOrCreateAbility<DoubleJumpAbility>("DoubleJump");
            var wallJump = FindOrCreateAbility<WallJumpAbility>("WallJump");

            if (child.abilities != null && child.abilities.Length > 0)
            {
                return;
            }

            child.abilities = new AbilityDefinition[] { doubleJump, wallJump };
            EditorUtility.SetDirty(child);
            AssetDatabase.SaveAssets();
        }

        // Perfectionist can stabilize the unstable platforms around.
        private static void AssignPerfectionistAbilities(PersonalityDefinition perfectionist)
        {
            var stabilize = FindOrCreateAbility<StabilizeAbility>("Stabilize");

            if (perfectionist.abilities != null && perfectionist.abilities.Length > 0)
            {
                return;
            }

            perfectionist.abilities = new AbilityDefinition[] { stabilize };
            EditorUtility.SetDirty(perfectionist);
            AssetDatabase.SaveAssets();
        }

        // Protector can dash.
        private static void AssignProtectorAbilities(PersonalityDefinition protector)
        {
            var dash = FindOrCreateAbility<DashAbility>("Dash");

            if (protector.abilities != null && protector.abilities.Length > 0)
            {
                return;
            }

            protector.abilities = new AbilityDefinition[] { dash };
            EditorUtility.SetDirty(protector);
            AssetDatabase.SaveAssets();
        }

        private static T FindOrCreateAbility<T>(string abilityName) where T : AbilityDefinition
        {
            string path = AbilitiesFolder + "/" + abilityName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            if (!AssetDatabase.IsValidFolder(AbilitiesFolder))
            {
                AssetDatabase.CreateFolder(DataFolder, "Abilities");
            }

            var ability = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(ability, path);
            return ability;
        }

        private static MovementParams FindOrCreateMovement(string personalityName, System.Action<MovementParams> configure)
        {
            string path = PersonalitiesFolder + "/" + personalityName + "Movement.asset";
            var existing = AssetDatabase.LoadAssetAtPath<MovementParams>(path);
            if (existing != null)
            {
                return existing;
            }

            var movement = ScriptableObject.CreateInstance<MovementParams>();
            configure(movement);
            AssetDatabase.CreateAsset(movement, path);
            return movement;
        }

        private static void ConfigurePerfectionist(MovementParams movement)
        {
            movement.fallGravityMultiplier = 1.4f;
        }

        private static void ConfigureChild(MovementParams movement)
        {
            movement.maxRunSpeed = 9.5f;
            movement.groundAcceleration = 80f;
            movement.groundDeceleration = 100f;
            movement.airAcceleration = 55f;
            movement.airDeceleration = 30f;
            movement.fallGravityMultiplier = 1.4f;
            movement.jumpHeight = 3.2f;
            movement.minJumpHeight = 0.9f;
            movement.timeToJumpApex = 0.38f;
        }

        private static void ConfigureProtector(MovementParams movement)
        {
            movement.maxRunSpeed = 5.5f;
            movement.groundAcceleration = 35f;
            movement.groundDeceleration = 55f;
            movement.airAcceleration = 20f;
            movement.airDeceleration = 12f;
            movement.jumpHeight = 1.8f;
            movement.minJumpHeight = 0.6f;
            movement.timeToJumpApex = 0.25f;
            movement.fallGravityMultiplier = 1.6f;
            movement.maxFallSpeed = 30f;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(DataFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Data");
            }

            if (!AssetDatabase.IsValidFolder(PersonalitiesFolder))
            {
                AssetDatabase.CreateFolder(DataFolder, "Personalities");
            }
        }
    }
}
