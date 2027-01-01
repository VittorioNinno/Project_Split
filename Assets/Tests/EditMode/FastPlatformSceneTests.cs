using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // The three fast platforms of the prototype room, as they are built in the scene.
    public class FastPlatformSceneTests
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";

        private MovingPlatform[] fast;

        [SetUp]
        public void OpenRoom()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Physics.SyncTransforms();
            fast = new[]
            {
                GameObject.Find("Fast Platform 1").GetComponent<MovingPlatform>(),
                GameObject.Find("Fast Platform 2").GetComponent<MovingPlatform>(),
                GameObject.Find("Fast Platform 3").GetComponent<MovingPlatform>()
            };
        }

        [Test]
        public void ThePlatformsAreFastStoppableAndHaveNoPauseAtTheEnds()
        {
            foreach (MovingPlatform platform in fast)
            {
                Assert.AreEqual(14f, platform.Speed, 1e-4f, platform.name);
                Assert.AreEqual(0f, platform.PauseAtPoints, 1e-4f, platform.name);
                Assert.IsTrue(platform.IsStoppable, platform.name);
                Assert.AreEqual(MovingPlatform.PathMode.Loop, platform.Mode, platform.name + " turns at its ends without stopping.");
                Assert.Greater(platform.Speed, platform.GripSpeed, platform.name);
            }
        }

        [Test]
        public void EachPlatformStaysStoppedThreeSecondsAndStartsAgainInEightTenthsOfASecond()
        {
            foreach (MovingPlatform platform in fast)
            {
                Assert.AreEqual(3f, platform.Stability.ownDuration, 1e-4f, platform.name);
                Assert.AreEqual(0.8f, platform.Stability.destabilizeDuration, 1e-4f, platform.name);
                Assert.LessOrEqual(platform.Stability.settleDuration, 0.2f, platform.name + " brakes very shortly.");
            }
        }

        [Test]
        public void ThePlatformsStartAtDifferentHeightsAndDirectionsSoTheyAreOutOfPhase()
        {
            for (int i = 0; i < fast.Length; i++)
            {
                for (int j = i + 1; j < fast.Length; j++)
                {
                    Assert.Greater(Mathf.Abs(fast[i].transform.position.y - fast[j].transform.position.y), 3f, fast[i].name + " and " + fast[j].name);
                }
            }

            Assert.Greater(fast[0].Points[0].y, 0f, "The first platform starts going up.");
            Assert.Less(fast[1].Points[0].y, 0f, "The second platform starts going down.");
            Assert.Greater(fast[2].Points[0].y, 0f, "The third platform starts going up from low.");
        }

        [Test]
        public void TheGapIsTooWideToJumpAndTheFarSideIsBelowTheLedge()
        {
            float ledgeEdge = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.x;
            Bounds far = GameObject.Find("Fast Far Platform").GetComponent<Collider>().bounds;

            Assert.GreaterOrEqual(far.min.x - ledgeEdge, 26f, "More than the longest measured jump, 22.6, with a margin.");
            Assert.Less(far.max.y, GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y);
            Assert.Greater(far.max.y, 10f, "The far platform is not a pit.");

            for (int i = 0; i < fast.Length; i++)
            {
                Bounds box = fast[i].GetComponent<Collider>().bounds;
                Assert.Greater(box.min.x, ledgeEdge, fast[i].name);
                Assert.Less(box.max.x, far.min.x, fast[i].name);
                if (i > 0)
                {
                    Assert.Greater(box.min.x - fast[i - 1].GetComponent<Collider>().bounds.max.x, 1.5f, "Platforms are in separate columns and never touch.");
                }
            }
        }

        [Test]
        public void TheCameraZoneIsListedInTheBodyAndCoversTheThreePlatformsAndTheFarSide()
        {
            var zone = GameObject.Find("Camera Zone Gap 5").GetComponent<ProjectSplit.CameraRig.CameraZone>();
            var body = Object.FindAnyObjectByType<ProjectSplit.CameraRig.SideCameraBody>();

            Assert.IsTrue(new System.Collections.Generic.List<ProjectSplit.CameraRig.CameraZone>(body.Zones).Contains(zone));
            foreach (MovingPlatform platform in fast)
            {
                Assert.IsTrue(zone.Contains(platform.transform.position), platform.name);
            }

            Assert.IsTrue(zone.Contains(GameObject.Find("Fast Far Platform").transform.position));
            Assert.IsTrue(zone.Contains(GameObject.Find("Respawn Point 10").transform.position));
        }

        [Test]
        public void EveryPlatformHasAVisualAChildTrailAndAReferenceToItsPlatform()
        {
            foreach (MovingPlatform platform in fast)
            {
                Assert.IsNotNull(platform.Visual, platform.name);
                Assert.IsNull(platform.Visual.GetComponent<Collider>(), platform.name);

                var trail = platform.GetComponent<FastPlatformTrail>();
                Assert.AreSame(platform, trail.Platform, platform.name);
                Assert.IsNotNull(trail.Trail.sharedMaterial, platform.name);
            }
        }

        [Test]
        public void TheRightWallIsBeyondTheFarPlatformAndItHasARespawnPoint()
        {
            Bounds far = GameObject.Find("Fast Far Platform").GetComponent<Collider>().bounds;

            Assert.Greater(GameObject.Find("Wall Right").GetComponent<Collider>().bounds.min.x, far.max.x);
            Assert.Greater(GameObject.Find("Respawn Point 10").transform.position.x, far.min.x);
            Assert.Less(GameObject.Find("Respawn Point 10").transform.position.x, far.max.x);
        }
    }
}
