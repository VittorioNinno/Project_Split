using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks that the tunnel of the prototype room only lets the small personality through.
    public class PrototypeRoomTests
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";
        private const float TunnelCenterX = 35f;

        [SetUp]
        public void OpenRoom()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
        }

        [Test]
        public void ChildFitsInTheTunnel()
        {
            Assert.IsFalse(IsBlocked(Load("Child")));
        }

        [Test]
        public void PerfectionistDoesNotFitInTheTunnel()
        {
            Assert.IsTrue(IsBlocked(Load("Perfectionist")));
        }

        [Test]
        public void ProtectorDoesNotFitInTheTunnel()
        {
            Assert.IsTrue(IsBlocked(Load("Protector")));
        }

        [Test]
        public void TheTunnelIsOnTheFloor()
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(TunnelCenterX, 1f, 0f), Vector3.down, out RaycastHit hit, 5f));
            Assert.AreEqual(0f, hit.point.y, 1e-3f);
        }

        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>(PersonalityAssets.PersonalitiesFolder + "/" + personalityName + ".asset");
        }

        // The capsule stands on the floor in the middle of the tunnel.
        private static bool IsBlocked(PersonalityDefinition personality)
        {
            var center = new Vector3(TunnelCenterX, personality.capsuleHeight * 0.5f, 0f);
            CapsuleCaster.GetCapsulePoints(center, personality.capsuleRadius, personality.capsuleHeight, out Vector3 bottom, out Vector3 top);

            // A hair of clearance above the floor, so the floor itself does not count.
            return Physics.CheckCapsule(bottom + Vector3.up * 0.01f, top, personality.capsuleRadius);
        }
    }
}
