using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ProjectSplit.CameraRig;

namespace ProjectSplit.Character.Editor.Tests
{
    // Opens Level01 and gives the measures of its blocks to the tests of each room.
    public abstract class Level01SceneFixture
    {
        private const string ScenePath = "Assets/Scenes/Level01.unity";
        private const float FieldOfView = 40f;

        [SetUp]
        public void OpenLevel()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
        }

        protected static GameObject Find(string name)
        {
            GameObject found = GameObject.Find(name);
            Assert.IsNotNull(found, name + " is missing.");
            return found;
        }

        protected static float Left(string name) => Find(name).GetComponent<Collider>().bounds.min.x;
        protected static float Right(string name) => Find(name).GetComponent<Collider>().bounds.max.x;
        protected static float Top(string name) => Find(name).GetComponent<Collider>().bounds.max.y;
        protected static float Bottom(string name) => Find(name).GetComponent<Collider>().bounds.min.y;
        protected static float Gap(string before, string after) => Left(after) - Right(before);

        protected static MovementParams LoadMovement(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<MovementParams>("Assets/Data/Personalities/" + personalityName + "Movement.asset");
        }

        protected static PersonalityDefinition LoadPersonality(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }

        protected static Bounds BridgeBounds(string name)
        {
            var structure = Find(name).GetComponent<FragmentedStructure>();
            var boxes = new List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            structure.GetOrderedBoxes(boxes);

            var bounds = new Bounds(structure.transform.TransformPoint(boxes[0].center), Vector3.zero);
            foreach ((Vector3 center, Quaternion rotation, Vector3 size) box in boxes)
            {
                bounds.Encapsulate(new Bounds(structure.transform.TransformPoint(box.center), box.size));
            }

            return bounds;
        }

        // True when the camera, standing where the character is, shows the whole area with a margin.
        protected static bool CameraShows(Vector2 character, Bounds area, float margin = 0.02f)
        {
            var body = Object.FindAnyObjectByType<SideCameraBody>();
            ZoneSettings settings = ZoneSelector.Select(body.Zones, character, body.Profile.DefaultZone);
            CameraFrame frame = CameraFrame.Create(character + settings.Offset, settings.Distance, FieldOfView, 16f / 9f);
            return frame.Contains(area, margin);
        }

        protected static Bounds Area(float xMin, float xMax, float yMin, float yMax)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(xMin, yMin, -1f), new Vector3(xMax, yMax, 1f));
            return bounds;
        }
    }
}
