using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.CameraRig.Editor
{
    // Adds the GameObject > Project Split > Camera Zone command and registers zones in the camera of the scene.
    public static class CameraMenu
    {
        [MenuItem("GameObject/Project Split/Camera Zone", false, 20)]
        private static void CreateZone(MenuCommand command)
        {
            var zoneObject = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "Camera Zone"));
            Undo.RegisterCreatedObjectUndo(zoneObject, "Create Camera Zone");

            StageUtility.PlaceGameObjectInCurrentStage(zoneObject);
            GameObjectUtility.SetParentAndAlign(zoneObject, command.context as GameObject);
            zoneObject.transform.position = GetSpawnPosition();

            var zone = Undo.AddComponent<CameraZone>(zoneObject);
            Register(zone);

            Selection.activeGameObject = zoneObject;
        }

        // Adds the zone to the list of every Side Camera Body of its scene. Returns false when there is none.
        public static bool Register(CameraZone zone)
        {
            SideCameraBody[] bodies = Object.FindObjectsByType<SideCameraBody>();
            bool registered = false;

            foreach (SideCameraBody body in bodies)
            {
                if (body.gameObject.scene != zone.gameObject.scene || Contains(body, zone))
                {
                    continue;
                }

                var serializedObject = new SerializedObject(body);
                SerializedProperty list = serializedObject.FindProperty("zones");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = zone;
                serializedObject.ApplyModifiedProperties();
                registered = true;
            }

            return registered || IsRegistered(zone);
        }

        // True when a Side Camera Body of the scene of the zone lists it.
        public static bool IsRegistered(CameraZone zone)
        {
            foreach (SideCameraBody body in Object.FindObjectsByType<SideCameraBody>())
            {
                if (body.gameObject.scene == zone.gameObject.scene && Contains(body, zone))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(SideCameraBody body, CameraZone zone)
        {
            foreach (CameraZone listed in body.Zones)
            {
                if (listed == zone)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector3 GetSpawnPosition()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            Vector3 pivot = sceneView != null ? sceneView.pivot : Vector3.zero;
            return new Vector3(pivot.x, pivot.y, 0f);
        }
    }
}
