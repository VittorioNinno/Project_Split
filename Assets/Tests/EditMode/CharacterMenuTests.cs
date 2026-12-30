using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        public void CanBeUndone()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            Assert.IsNotNull(Selection.activeGameObject);

            Undo.PerformUndo();

            Assert.IsNull(GameObject.Find("Character"));
        }

        private static Object GetReference(Object target, string fieldName)
        {
            return new SerializedObject(target).FindProperty(fieldName).objectReferenceValue;
        }
    }
}
