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

        [Test]
        public void TheDoubleJumpPlatformNeedsTheDoubleJump()
        {
            PersonalityDefinition child = Load("Child");
            var doubleJump = (DoubleJumpAbility)child.abilities[0];
            float top = TopOf("Double Jump Platform");

            Assert.Greater(top, child.movementParams.jumpHeight);
            Assert.LessOrEqual(top, child.movementParams.jumpHeight + doubleJump.jumpHeight);
        }

        [Test]
        public void TheWallJumpShaftIsTallerThanTheDoubleJumpCanReach()
        {
            PersonalityDefinition child = Load("Child");
            var doubleJump = (DoubleJumpAbility)child.abilities[0];

            Assert.Greater(TopOf("Wall Jump Top"), child.movementParams.jumpHeight + doubleJump.jumpHeight);
            Assert.Greater(TopOf("Wall Jump Left"), TopOf("Wall Jump Top"));
        }

        [Test]
        public void TheDashZoneHasABarrierThatRestoresAfterTheRespawn()
        {
            var barrier = GameObject.Find("Breakable Barrier").GetComponent<BreakableBarrier>();
            Assert.IsNotNull(barrier);

            var respawns = new SerializedObject(barrier).FindProperty("respawns");
            Assert.AreEqual(1, respawns.arraySize);
            Assert.IsNotNull(respawns.GetArrayElementAtIndex(0).objectReferenceValue);
        }

        [Test]
        public void TheBarrierIsTooHighToJumpOver()
        {
            float top = GameObject.Find("Breakable Barrier").GetComponent<Collider>().bounds.max.y;
            float highestJump = Load("Child").movementParams.jumpHeight + ((DoubleJumpAbility)Load("Child").abilities[0]).jumpHeight;

            Assert.Greater(top, highestJump);
        }

        [Test]
        public void TheDashGapIsInTheRangeOnlyTheFullSequenceCrosses()
        {
            float start = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.x;
            float end = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.min.x;
            float gap = end - start;

            // Measured limits: 13.7 with a dash but no double jump, 15.0 with dash, switch to Child and double jump.
            Assert.Greater(gap, 14.3f);
            Assert.Less(gap, 14.9f);
        }

        [Test]
        public void TheBarrierStandsBeforeTheGap()
        {
            float barrier = GameObject.Find("Breakable Barrier").GetComponent<Collider>().bounds.max.x;
            float start = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.x;

            Assert.Less(barrier, start);
            Assert.AreEqual(1.5f, start - barrier, 0.01f);
        }

        [Test]
        public void TheShaftWallsAreCloseEnoughForTheWallJump()
        {
            float leftFace = GameObject.Find("Wall Jump Left").GetComponent<MeshCollider>().bounds.max.x;
            float rightFace = GameObject.Find("Wall Jump Right").GetComponent<MeshCollider>().bounds.min.x;
            PersonalityDefinition child = Load("Child");
            var wallJump = (WallJumpAbility)child.abilities[1];

            float gap = rightFace - leftFace - 2f * child.capsuleRadius;
            Assert.Greater(gap, 0f);
            Assert.Less(gap, wallJump.pushSpeed * 0.5f);
        }

        private static float TopOf(string objectName)
        {
            return GameObject.Find(objectName).GetComponent<MeshCollider>().bounds.max.y;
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
