using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectSplit.Character.Editor
{
    // Adds the GameObject > Project Split > Character command that builds a ready to use character.
    public static class CharacterMenu
    {
        private const string MenuPath = "GameObject/Project Split/Character";
        private const string ActionsAssetName = "PlayerControls";
        private const string ParametersFolder = "Assets/Data/Character";
        private const string ParametersPath = ParametersFolder + "/DefaultMovementParams.asset";

        [MenuItem(MenuPath, false, 10)]
        private static void CreateCharacter(MenuCommand command)
        {
            GameObject character = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(character, "Create Character");
            character.name = GameObjectUtility.GetUniqueNameForSibling(null, "Character");

            StageUtility.PlaceGameObjectInCurrentStage(character);
            GameObjectUtility.SetParentAndAlign(character, command.context as GameObject);
            character.transform.position = GetSpawnPosition();

            var body = Undo.AddComponent<Rigidbody>(character);
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var input = Undo.AddComponent<CharacterInput>(character);
            AssignReference(input, "actionsAsset", FindActionsAsset());

            var motor = Undo.AddComponent<CharacterMotor>(character);
            AssignReference(motor, "input", input);
            AssignReference(motor, "parameters", FindOrCreateParameters());

            Undo.AddComponent<FallRespawn>(character);

            Selection.activeGameObject = character;
        }

        private static Vector3 GetSpawnPosition()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            Vector3 pivot = sceneView != null ? sceneView.pivot : Vector3.zero;

            // Gameplay happens on the X/Y plane, so the character is placed at depth 0.
            return new Vector3(pivot.x, pivot.y, 0f);
        }

        private static void AssignReference(Object target, string fieldName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(fieldName).objectReferenceValue = value;
            serializedObject.ApplyModifiedProperties();
        }

        private static InputActionAsset FindActionsAsset()
        {
            string[] guids = AssetDatabase.FindAssets(ActionsAssetName + " t:InputActionAsset");
            if (guids.Length == 0)
            {
                Debug.LogError("No input actions asset named " + ActionsAssetName + " was found. Assign one to the Character Input component.");
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static MovementParams FindOrCreateParameters()
        {
            string[] guids = AssetDatabase.FindAssets("t:MovementParams");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<MovementParams>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (!AssetDatabase.IsValidFolder(ParametersFolder))
            {
                AssetDatabase.CreateFolder("Assets/Data", "Character");
            }

            var parameters = ScriptableObject.CreateInstance<MovementParams>();
            AssetDatabase.CreateAsset(parameters, ParametersPath);
            return parameters;
        }
    }
}
