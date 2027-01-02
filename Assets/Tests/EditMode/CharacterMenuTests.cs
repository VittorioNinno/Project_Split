using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks the GameObject > Project Split > Character command.
    public class CharacterMenuTests
    {
        private const string MenuPath = "GameObject/Project Split/Character";

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Selection.activeGameObject = null;
        }

        [Test]
        public void CreatesAConfiguredCharacter()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MenuPath));

            GameObject character = Selection.activeGameObject;
            Assert.IsNotNull(character);
            Assert.IsNotNull(character.GetComponent<CharacterInput>());
            Assert.IsNotNull(character.GetComponent<CharacterMotor>());
            Assert.IsNotNull(character.GetComponent<FallRespawn>());

            var body = character.GetComponent<Rigidbody>();
            Assert.IsTrue(body.isKinematic);
            Assert.IsFalse(body.useGravity);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, body.interpolation);
            Assert.AreEqual(0f, character.transform.position.z, 1e-4f);

            Assert.IsNotNull(GetReference(character.GetComponent<CharacterInput>(), "actionsAsset"));
            Assert.IsNotNull(GetReference(character.GetComponent<CharacterMotor>(), "input"));
            Assert.IsNotNull(GetReference(character.GetComponent<CharacterMotor>(), "parameters"));
        }

        [Test]
        public void CreatesAPersonalityCharacterWithAVisualChild()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            GameObject character = Selection.activeGameObject;

            var personalityBody = character.GetComponent<PersonalityBody>();
            var appearance = character.GetComponent<PersonalityAppearance>();
            var switcher = character.GetComponent<PersonalitySwitcher>();
            Assert.IsNotNull(personalityBody);
            Assert.IsNotNull(appearance);
            Assert.IsNotNull(switcher);

            Transform visual = character.transform.Find("Visual");
            Assert.IsNotNull(visual);
            Assert.IsNull(visual.GetComponent<Collider>());
            Assert.IsNull(character.GetComponent<MeshRenderer>());

            Assert.IsNotNull(GetReference(personalityBody, "motor"));
            Assert.IsNotNull(GetReference(personalityBody, "initialPersonality"));
            Assert.AreSame(visual.GetComponent<Renderer>(), GetReference(appearance, "visual"));
            Assert.AreSame(personalityBody, GetReference(appearance, "body"));

            var reaction = character.GetComponent<SwitchRefusedReaction>();
            Assert.IsNotNull(reaction);
            Assert.AreSame(personalityBody, GetReference(reaction, "body"));
            Assert.AreSame(visual, GetReference(reaction, "visual"));
            var abilities = character.GetComponent<CharacterAbilities>();
            Assert.IsNotNull(abilities);
            Assert.AreSame(abilities, GetReference(character.GetComponent<CharacterMotor>(), "abilities"));
            Assert.AreSame(abilities, GetReference(personalityBody, "abilities"));

            Assert.IsNotNull(GetReference(switcher, "input"));
            Assert.AreSame(personalityBody, GetReference(switcher, "body"));

            SerializedProperty list = new SerializedObject(switcher).FindProperty("personalities");
            Assert.AreEqual(3, list.arraySize);
            Assert.AreEqual("Perfectionist", ((PersonalityDefinition)list.GetArrayElementAtIndex(0).objectReferenceValue).personalityName);
            Assert.AreEqual("Child", ((PersonalityDefinition)list.GetArrayElementAtIndex(1).objectReferenceValue).personalityName);
            Assert.AreEqual("Protector", ((PersonalityDefinition)list.GetArrayElementAtIndex(2).objectReferenceValue).personalityName);
        }

        [Test]
        public void TheCapsuleMatchesTheFirstPersonality()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            GameObject character = Selection.activeGameObject;

            var capsule = character.GetComponent<CapsuleCollider>();
            var initial = (PersonalityDefinition)GetReference(character.GetComponent<PersonalityBody>(), "initialPersonality");
            Assert.AreEqual(initial.capsuleHeight, capsule.height, 1e-4f);
            Assert.AreEqual(initial.capsuleRadius, capsule.radius, 1e-4f);
        }

        [Test]
        public void CanBeUndone()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            Assert.IsNotNull(Selection.activeGameObject);

            Undo.PerformUndo();

            Assert.IsNull(GameObject.Find("Character"));
            Assert.IsNull(GameObject.Find("Visual"));
        }

        [Test]
        public void TheCharacterHasTheStabilizeEmitterAndItsWave()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            GameObject character = Selection.activeGameObject;

            var emitter = character.GetComponent<StabilizeEmitter>();
            Assert.IsNotNull(emitter);
            Assert.AreSame(character.GetComponent<CharacterAbilities>(), GetReference(emitter, "abilities"));

            var wave = GetReference(emitter, "wave") as StabilizeWave;
            Assert.IsNotNull(wave);
            Assert.AreSame(character.transform, wave.transform.parent);
        }

        [Test]
        public void CreatesAnUnstablePlatformWithALookAndASlopeReference()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Unstable Platform"));

            GameObject platformObject = Selection.activeGameObject;
            var platform = platformObject.GetComponent<UnstablePlatform>();
            Assert.IsNotNull(platform);
            Assert.IsNotNull(platformObject.GetComponent<BoxCollider>());
            Assert.IsTrue(platformObject.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(0f, platformObject.transform.position.z, 1e-4f);

            var look = GetReference(platform, "visual") as Transform;
            Assert.IsNotNull(look);
            Assert.IsNull(look.GetComponent<Collider>());
            Assert.IsNotNull(GetReference(platform, "slopeReference"));
        }

        [Test]
        public void TheUnstablePlatformInspectorWarnsAboutTheLookAndTheSlopeReference()
        {
            var platformObject = new GameObject("Platform", typeof(BoxCollider), typeof(UnstablePlatform));
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(platformObject.GetComponent<UnstablePlatform>());

            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();

            Assert.AreEqual(2, warnings.Count);
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("look")));
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("slope reference")));

            Object.DestroyImmediate(editor);
            Object.DestroyImmediate(platformObject);
        }

        [Test]
        public void TheUnstablePlatformInspectorWarnsWhenTheTiltIsSteeperThanTheWalkableSlope()
        {
            var movement = ScriptableObject.CreateInstance<MovementParams>();
            movement.maxSlopeAngle = 30f;
            var platformObject = new GameObject("Platform", typeof(BoxCollider), typeof(UnstablePlatform));
            var platform = platformObject.GetComponent<UnstablePlatform>();
            var serialized = new SerializedObject(platform);
            serialized.FindProperty("slopeReference").objectReferenceValue = movement;
            serialized.FindProperty("tilt").floatValue = 40f;
            serialized.FindProperty("visual").objectReferenceValue = platformObject.transform;
            serialized.ApplyModifiedProperties();

            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(platform);
            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();

            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("steeper", warnings[0].text);
            Assert.AreEqual(30f, platform.MaxTilt, 1e-4f);

            Object.DestroyImmediate(editor);
            Object.DestroyImmediate(platformObject);
            Object.DestroyImmediate(movement);
        }

        [Test]
        public void TheStabilizeEmitterInspectorWarnsAboutMissingReferences()
        {
            var emitterObject = new GameObject("Emitter", typeof(StabilizeEmitter));
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(emitterObject.GetComponent<StabilizeEmitter>());

            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();

            Assert.AreEqual(2, warnings.Count);

            Object.DestroyImmediate(editor);
            Object.DestroyImmediate(emitterObject);
        }

        [Test]
        public void CreatesAMovingPlatformWithAPathAndABoxCollider()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Moving Platform"));

            GameObject platformObject = Selection.activeGameObject;
            var platform = platformObject.GetComponent<MovingPlatform>();
            Assert.IsNotNull(platform);
            Assert.IsNotNull(platformObject.GetComponent<BoxCollider>());
            Assert.Greater(platform.Points.Count, 0);

            var body = platformObject.GetComponent<Rigidbody>();
            Assert.IsTrue(body.isKinematic);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, body.interpolation);
            Assert.AreEqual(0f, platformObject.transform.position.z, 1e-4f);
        }

        [Test]
        public void TheMovingPlatformInspectorWarnsAboutAMissingCollider()
        {
            var platformObject = new GameObject("Platform", typeof(MovingPlatform));
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(platformObject.GetComponent<MovingPlatform>());

            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();

            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("no collider", warnings[0].text);

            Object.DestroyImmediate(editor);
            Object.DestroyImmediate(platformObject);
        }

        private static Object GetReference(Object target, string fieldName)
        {
            return new SerializedObject(target).FindProperty(fieldName).objectReferenceValue;
        }
    }
}
