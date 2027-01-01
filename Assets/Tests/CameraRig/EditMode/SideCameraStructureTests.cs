using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.CameraRig.Editor.Tests
{
    // Checks how the camera is built: a single target in one place, its own assembly name, and the zone menu.
    public class SideCameraStructureTests
    {
        private const string ZoneMenuPath = "GameObject/Project Split/Camera Zone";

        [Test]
        public void OnlyTheSubjectComponentTouchesTheCharacterAndTheRestSeesASubjectState()
        {
            Type[] cameraTypes =
            {
                typeof(SideCameraBody), typeof(SideCameraSolver), typeof(HorizontalLook), typeof(VerticalFraming),
                typeof(ZoneSelector), typeof(CameraZone)
            };

            foreach (Type type in cameraTypes)
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    Assert.AreNotEqual("ProjectSplit.Character", field.FieldType.Namespace, type.Name + "." + field.Name + " must not hold a character type.");
                }
            }

            Assert.IsTrue(typeof(SideCameraSubject).GetProperty(nameof(SideCameraSubject.State)).PropertyType == typeof(SubjectState));
        }

        [Test]
        public void TheCameraBodyFramesOneSubject()
        {
            FieldInfo[] subjects = Array.FindAll(
                typeof(SideCameraBody).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public),
                field => typeof(SideCameraSubject).IsAssignableFrom(field.FieldType));

            Assert.AreEqual(1, subjects.Length);
        }

        [Test]
        public void TheCameraAssemblyAndNamespaceDoNotClashWithTheEngineCamera()
        {
            Assert.AreEqual("ProjectSplit.CameraRig", typeof(SideCameraBody).Assembly.GetName().Name);
            Assert.AreEqual("ProjectSplit.CameraRig", typeof(SideCameraBody).Namespace);
            Assert.AreEqual("ProjectSplit.CameraRig.Editor", typeof(CameraMenu).Namespace);
        }

        [Test]
        public void TheZoneMenuCreatesAZoneAndRegistersItInTheCamera()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Camera", typeof(Unity.Cinemachine.CinemachineCamera), typeof(SideCameraBody));
            var body = cameraObject.GetComponent<SideCameraBody>();

            Assert.IsTrue(EditorApplication.ExecuteMenuItem(ZoneMenuPath));

            CameraZone zone = Selection.activeGameObject.GetComponent<CameraZone>();
            Assert.IsNotNull(zone);
            Assert.AreEqual(0f, zone.transform.position.z, 1e-4f);
            Assert.Contains(zone, new System.Collections.Generic.List<CameraZone>(body.Zones));
            Assert.IsTrue(CameraMenu.IsRegistered(zone));
        }

        [Test]
        public void AZoneDoesNotAskForAnEmptyArea()
        {
            var zoneObject = new GameObject("Zone", typeof(CameraZone));
            var serialized = new SerializedObject(zoneObject.GetComponent<CameraZone>());
            serialized.FindProperty("size").vector2Value = Vector2.zero;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.Greater(zoneObject.GetComponent<CameraZone>().Area.width, 0f);
            UnityEngine.Object.DestroyImmediate(zoneObject);
        }

        [Test]
        public void TheHighestPriorityZoneWinsAndTheSmallerOneBreaksATie()
        {
            var big = MakeZone("Big", new Vector2(40f, 40f), 0, 30f);
            var small = MakeZone("Small", new Vector2(10f, 10f), 0, 18f);
            var important = MakeZone("Important", new Vector2(40f, 40f), 5, 12f);
            var fallback = new ZoneSettings(14f, Vector2.zero, 1f);

            var zones = new System.Collections.Generic.List<CameraZone> { big, small };
            Assert.AreEqual(18f, ZoneSelector.Select(zones, Vector2.zero, fallback).Distance);
            Assert.AreEqual(30f, ZoneSelector.Select(zones, new Vector2(15f, 0f), fallback).Distance);
            Assert.AreEqual(14f, ZoneSelector.Select(zones, new Vector2(100f, 0f), fallback).Distance);

            zones.Add(important);
            Assert.AreEqual(12f, ZoneSelector.Select(zones, Vector2.zero, fallback).Distance);

            zones.Add(null);
            Assert.AreEqual(12f, ZoneSelector.Select(zones, Vector2.zero, fallback).Distance);

            foreach (CameraZone zone in new[] { big, small, important })
            {
                UnityEngine.Object.DestroyImmediate(zone.gameObject);
            }
        }

        private static CameraZone MakeZone(string zoneName, Vector2 size, int priority, float distance)
        {
            var zoneObject = new GameObject(zoneName);
            var zone = zoneObject.AddComponent<CameraZone>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("size").vector2Value = size;
            serialized.FindProperty("priority").intValue = priority;
            serialized.FindProperty("distance").floatValue = distance;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return zone;
        }
    }
}
