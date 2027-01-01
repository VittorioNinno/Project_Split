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
