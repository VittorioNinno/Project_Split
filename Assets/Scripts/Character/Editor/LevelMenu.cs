using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Adds the GameObject > Project Split commands for unlocking personalities and showing control hints.
    public static class LevelMenu
    {
        [MenuItem("GameObject/Project Split/Personality Roster", false, 20)]
        private static void CreateRoster(MenuCommand command)
        {
            GameObject rosterObject = CreateObject("Personality Roster", command);
            var roster = Undo.AddComponent<PersonalityRoster>(rosterObject);

            PersonalityDefinition[] personalities = PersonalityAssets.FindOrCreateAll();
            var serialized = new SerializedObject(roster);
            SerializedProperty start = serialized.FindProperty("unlockedAtStart");
            start.arraySize = 1;
            start.GetArrayElementAtIndex(0).objectReferenceValue = personalities[0];
            serialized.ApplyModifiedProperties();

            foreach (PersonalitySwitcher switcher in Object.FindObjectsByType<PersonalitySwitcher>())
            {
                var switcherSerialized = new SerializedObject(switcher);
                switcherSerialized.FindProperty("roster").objectReferenceValue = roster;
                switcherSerialized.ApplyModifiedProperties();
            }

            Selection.activeGameObject = rosterObject;
        }

        [MenuItem("GameObject/Project Split/Personality Unlock Point", false, 21)]
        private static void CreateUnlockPoint(MenuCommand command)
        {
            GameObject pointObject = CreateObject("Personality Unlock Point", command);
            var area = Undo.AddComponent<BoxCollider>(pointObject);
            area.isTrigger = true;
            area.size = new Vector3(2f, 4f, 8f);

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.name = "Marker";
            Undo.RegisterCreatedObjectUndo(marker, "Create Personality Unlock Point");
            marker.transform.SetParent(pointObject.transform, false);
            marker.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);

            var point = Undo.AddComponent<PersonalityUnlockPoint>(pointObject);
            var serialized = new SerializedObject(point);
            serialized.FindProperty("marker").objectReferenceValue = marker.transform;
            serialized.FindProperty("roster").objectReferenceValue = Object.FindAnyObjectByType<PersonalityRoster>();
            serialized.ApplyModifiedProperties();

            Selection.activeGameObject = pointObject;
        }

        [MenuItem("GameObject/Project Split/Control Hint Zone", false, 22)]
        private static void CreateControlHintZone(MenuCommand command)
        {
            GameObject zoneObject = CreateObject("Control Hint Zone", command);
            var area = Undo.AddComponent<BoxCollider>(zoneObject);
            area.isTrigger = true;
            area.size = new Vector3(6f, 6f, 8f);

            var labelObject = new GameObject("Label", typeof(TextMesh));
            Undo.RegisterCreatedObjectUndo(labelObject, "Create Control Hint Zone");
            labelObject.transform.SetParent(zoneObject.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 2.5f, 0f);

            var zone = Undo.AddComponent<ControlHintZone>(zoneObject);
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("label").objectReferenceValue = labelObject.GetComponent<TextMesh>();
            serialized.FindProperty("style").objectReferenceValue = ControlHintAssets.FindOrCreateStyle();
            serialized.FindProperty("input").objectReferenceValue = Object.FindAnyObjectByType<CharacterInput>();
            serialized.ApplyModifiedProperties();

            Selection.activeGameObject = zoneObject;
        }

        private static GameObject CreateObject(string objectName, MenuCommand command)
        {
            var created = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, objectName));
            Undo.RegisterCreatedObjectUndo(created, "Create " + objectName);
            StageUtility.PlaceGameObjectInCurrentStage(created);
            GameObjectUtility.SetParentAndAlign(created, command.context as GameObject);
            SceneView sceneView = SceneView.lastActiveSceneView;
            Vector3 pivot = sceneView != null ? sceneView.pivot : Vector3.zero;
            created.transform.position = new Vector3(pivot.x, pivot.y, 0f);
            return created;
        }
    }
}
