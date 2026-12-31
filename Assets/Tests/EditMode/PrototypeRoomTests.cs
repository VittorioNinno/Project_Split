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
        public void TheTwoGapsHaveTheRequestedWidths()
        {
            Assert.AreEqual(12.5f, Gap("Floor C", "Dash Middle Platform"), 0.01f);
            Assert.AreEqual(16.5f, Gap("Dash Middle Platform", "Dash End Platform"), 0.01f);
        }

        [Test]
        public void TheGapsAreAtTheSameHeight()
        {
            float floor = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.y;

            Assert.AreEqual(floor, GameObject.Find("Dash Middle Platform").GetComponent<Collider>().bounds.max.y, 1e-3f);
            Assert.AreEqual(floor, GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.max.y, 1e-3f);
        }

        [Test]
        public void TheBarrierStandsBeforeTheFirstGapWithAFreeRunwayAfterIt()
        {
            float barrier = GameObject.Find("Breakable Barrier").GetComponent<Collider>().bounds.max.x;
            float edge = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.x;

            Assert.GreaterOrEqual(edge - barrier, 10f);
        }

        [Test]
        public void EachGapHasARunwayAndARespawnPointBeforeIt()
        {
            float firstEdge = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.x;
            float secondEdge = GameObject.Find("Dash Middle Platform").GetComponent<Collider>().bounds.max.x;
            float firstPoint = GameObject.Find("Respawn Point 1").transform.position.x;
            float secondPoint = GameObject.Find("Respawn Point 2").transform.position.x;
            float middleStart = GameObject.Find("Dash Middle Platform").GetComponent<Collider>().bounds.min.x;

            Assert.Less(firstPoint, GameObject.Find("Breakable Barrier").GetComponent<Collider>().bounds.min.x);
            Assert.Greater(secondPoint, middleStart);
            Assert.GreaterOrEqual(secondEdge - secondPoint, 10f);
            Assert.Less(firstPoint, firstEdge);
        }

        [Test]
        public void TheRespawnPointsAreTriggers()
        {
            foreach (string pointName in new[] { "Respawn Point 1", "Respawn Point 2" })
            {
                GameObject point = GameObject.Find(pointName);
                Assert.IsNotNull(point.GetComponent<RespawnPoint>());
                Assert.IsTrue(point.GetComponent<Collider>().isTrigger);
            }
        }

        [Test]
        public void TheWellCanBeEnteredOnFootByEveryPersonality()
        {
            float floor = GameObject.Find("Floor B").GetComponent<Collider>().bounds.max.y;
            float tallest = 0f;
            float widest = 0f;
            foreach (string personalityName in new[] { "Perfectionist", "Child", "Protector" })
            {
                PersonalityDefinition personality = Load(personalityName);
                tallest = Mathf.Max(tallest, personality.capsuleHeight);
                widest = Mathf.Max(widest, personality.capsuleRadius * 2f);
            }

            foreach (string wallName in new[] { "Wall Jump Left", "Wall Jump Right" })
            {
                float opening = GameObject.Find(wallName).GetComponent<Collider>().bounds.min.y - floor;
                Assert.GreaterOrEqual(opening, tallest + 0.1f, wallName + " leaves too little height below it.");
            }

            float leftFace = GameObject.Find("Wall Jump Left").GetComponent<Collider>().bounds.max.x;
            float rightFace = GameObject.Find("Wall Jump Right").GetComponent<Collider>().bounds.min.x;
            Assert.GreaterOrEqual(rightFace - leftFace, widest);
        }

        [Test]
        public void TheWellStartsAboveTheFloorButTheWallsAreTallEnoughToClimb()
        {
            float floor = GameObject.Find("Floor B").GetComponent<Collider>().bounds.max.y;
            float leftTop = GameObject.Find("Wall Jump Left").GetComponent<Collider>().bounds.max.y;
            float rightTop = GameObject.Find("Wall Jump Right").GetComponent<Collider>().bounds.max.y;

            Assert.Greater(leftTop - floor, rightTop - floor);
            Assert.Greater(rightTop - floor, 6f);
        }

        private static float Gap(string before, string after)
        {
            return GameObject.Find(after).GetComponent<Collider>().bounds.min.x - GameObject.Find(before).GetComponent<Collider>().bounds.max.x;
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
