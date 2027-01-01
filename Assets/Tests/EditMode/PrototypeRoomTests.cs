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

        [Test]
        public void TheUnstableZoneHasTheSinglePlatformAndTheRowOfThree()
        {
            foreach (string platformName in new[] { "Unstable Single", "Unstable First", "Unstable Second", "Unstable Third" })
            {
                GameObject platformObject = GameObject.Find(platformName);
                Assert.IsNotNull(platformObject, platformName);
                Assert.IsNotNull(platformObject.GetComponent<UnstablePlatform>());
                Assert.IsInstanceOf<BoxCollider>(platformObject.GetComponent<Collider>());
                Assert.IsNotNull(platformObject.GetComponent<UnstablePlatform>().SlopeReference);
            }

            float ledgeEnd = GameObject.Find("Moving Zone Ledge").GetComponent<Collider>().bounds.max.x;
            Assert.GreaterOrEqual(GameObject.Find("Unstable Single").GetComponent<Collider>().bounds.min.x, ledgeEnd);
            Assert.GreaterOrEqual(GameObject.Find("Wall Right").GetComponent<Collider>().bounds.min.x, GameObject.Find("Stabilize Exit").GetComponent<Collider>().bounds.max.x);
        }

        [Test]
        public void FromTheStartOfTheRowOnlyTheFirstTwoPlatformsAreInReachWithRoomToSpare()
        {
            var stabilize = (StabilizeAbility)Load("Perfectionist").abilities[0];
            Vector3 start = GameObject.Find("Respawn Point 6").transform.position;
            Vector3 second = GameObject.Find("Unstable Second").transform.position;

            float toFirst = Distance("Unstable First", start);
            float toSecond = Distance("Unstable Second", start);
            float toThird = Distance("Unstable Third", start);

            Assert.Less(toSecond + 0.5f, stabilize.radius, "the second platform is well inside the reach");
            Assert.Greater(toThird - 0.5f, stabilize.radius, "the third platform is well outside the reach");
            Assert.Less(toFirst, toSecond);
            Assert.Less(Distance("Unstable Third", second), stabilize.radius, "from the second platform the third is in reach");
        }

        [Test]
        public void TheThirdPlatformNeedsTheDoubleJumpOfChild()
        {
            float rise = GameObject.Find("Unstable Third").GetComponent<Collider>().bounds.max.y - GameObject.Find("Unstable Second").GetComponent<Collider>().bounds.max.y;
            PersonalityDefinition child = Load("Child");
            var doubleJump = (DoubleJumpAbility)child.abilities[0];

            float singleJump = child.movementParams.jumpHeight;
            foreach (string personalityName in new[] { "Perfectionist", "Protector" })
            {
                Assert.Less(Load(personalityName).movementParams.jumpHeight + 0.5f, rise, personalityName + " cannot jump that high");
            }

            Assert.Less(singleJump + 0.5f, rise, "a single jump of Child is not enough");
            Assert.Greater(singleJump + doubleJump.jumpHeight - 1f, rise, "the double jump of Child is enough with room to spare");
        }

        [Test]
        public void TheUnstableZoneHasRespawnPoints()
        {
            foreach (string pointName in new[] { "Respawn Point 5", "Respawn Point 6", "Respawn Point 7" })
            {
                GameObject point = GameObject.Find(pointName);
                Assert.IsNotNull(point.GetComponent<RespawnPoint>(), pointName);
                Assert.IsTrue(point.GetComponent<Collider>().isTrigger);
            }
        }

        [Test]
        public void TheCharacterCanStabilize()
        {
            var emitter = Object.FindAnyObjectByType<StabilizeEmitter>();
            Assert.IsNotNull(emitter);
            Assert.IsNotNull(emitter.GetComponentInChildren<StabilizeWave>());
        }

        private static float Distance(string platformName, Vector3 point)
        {
            return (GameObject.Find(platformName).GetComponent<Collider>().ClosestPoint(point) - point).magnitude;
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

        private static float ColliderTop(string objectName)
        {
            return GameObject.Find(objectName).GetComponent<Collider>().bounds.max.y;
        }

        private static float ColliderLeft(string objectName)
        {
            return GameObject.Find(objectName).GetComponent<Collider>().bounds.min.x;
        }

        // The ordered boxes of a structure in world space, as a list of bounds (the pieces are not rotated once ordered).
        private static System.Collections.Generic.List<Bounds> OrderedBounds(FragmentedStructure structure)
        {
            var boxes = new System.Collections.Generic.List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            structure.GetOrderedBoxes(boxes);

            var bounds = new System.Collections.Generic.List<Bounds>();
            foreach ((Vector3 center, Quaternion rotation, Vector3 size) in boxes)
            {
                bounds.Add(new Bounds(structure.transform.TransformPoint(center), size));
            }

            return bounds;
        }

        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>(PersonalityAssets.PersonalitiesFolder + "/" + personalityName + ".asset");
        }

        // The capsule stands on the floor in the middle of the tunnel.
        [Test]
        public void TheMovingPlatformZoneComesAfterTheLastPlatformAndDoesNotBlockTheRest()
        {
            float lastPlatformEnd = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.max.x;

            foreach (string zoneName in new[] { "Horizontal Platform", "Vertical Platform", "Moving Zone Island", "Moving Zone Ledge" })
            {
                Bounds bounds = GameObject.Find(zoneName).GetComponent<Collider>().bounds;
                Assert.GreaterOrEqual(bounds.min.x, lastPlatformEnd, zoneName + " must not reach the rest of the room.");
            }

            Assert.GreaterOrEqual(GameObject.Find("Wall Right").GetComponent<Collider>().bounds.min.x, GameObject.Find("Moving Zone Ledge").GetComponent<Collider>().bounds.max.x);
        }

        [Test]
        public void TheHorizontalPlatformLinksTheEndPlatformToTheIsland()
        {
            var platform = GameObject.Find("Horizontal Platform").GetComponent<MovingPlatform>();
            Bounds start = platform.GetComponent<Collider>().bounds;
            float endEdge = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.max.x;
            Bounds island = GameObject.Find("Moving Zone Island").GetComponent<Collider>().bounds;

            Assert.LessOrEqual(start.min.x - endEdge, 1f, "At its start the platform must be next to the end platform.");
            Assert.LessOrEqual(island.min.x - (start.max.x + platform.Points[0].x), 1f, "At its end the platform must be next to the island.");
            Assert.AreEqual(0f, platform.Points[0].y, 1e-4f);
            Assert.AreEqual(island.max.y, start.max.y, 1e-3f, "The platform must be at the height of the ground.");
        }

        [Test]
        public void TheVerticalPlatformLinksTheIslandToTheLedge()
        {
            var platform = GameObject.Find("Vertical Platform").GetComponent<MovingPlatform>();
            Bounds start = platform.GetComponent<Collider>().bounds;
            Bounds island = GameObject.Find("Moving Zone Island").GetComponent<Collider>().bounds;
            Bounds ledge = GameObject.Find("Moving Zone Ledge").GetComponent<Collider>().bounds;

            Assert.LessOrEqual(start.min.x - island.max.x, 1f, "The platform must be next to the island.");
            Assert.LessOrEqual(ledge.min.x - start.max.x, 1f, "The platform must be next to the ledge.");
            Assert.AreEqual(island.max.y, start.max.y, 1e-3f, "At the bottom the platform is at the height of the island.");
            Assert.AreEqual(ledge.max.y, start.max.y + platform.Points[0].y, 1e-3f, "At the top the platform is at the height of the ledge.");
            Assert.AreEqual(0f, platform.Points[0].x, 1e-4f);
        }

        [Test]
        public void TheMovingZoneHasRespawnPointsBeforeAndAfterTheFirstPlatform()
        {
            float horizontalStart = GameObject.Find("Horizontal Platform").GetComponent<Collider>().bounds.min.x;
            float islandStart = GameObject.Find("Moving Zone Island").GetComponent<Collider>().bounds.min.x;
            float endStart = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.min.x;

            foreach (string pointName in new[] { "Respawn Point 3", "Respawn Point 4" })
            {
                GameObject point = GameObject.Find(pointName);
                Assert.IsNotNull(point.GetComponent<RespawnPoint>());
                Assert.IsTrue(point.GetComponent<Collider>().isTrigger);
            }

            Assert.Greater(GameObject.Find("Respawn Point 3").transform.position.x, endStart);
            Assert.Less(GameObject.Find("Respawn Point 3").transform.position.x, horizontalStart);
            Assert.Greater(GameObject.Find("Respawn Point 4").transform.position.x, islandStart);
        }

        [Test]
        public void TheMovingPlatformsAreSetUpToMove()
        {
            foreach (string platformName in new[] { "Horizontal Platform", "Vertical Platform" })
            {
                GameObject platformObject = GameObject.Find(platformName);
                var platform = platformObject.GetComponent<MovingPlatform>();
                Assert.Greater(platform.Points.Count, 0);
                Assert.Greater(platform.Speed, 0f);

                var body = platformObject.GetComponent<Rigidbody>();
                Assert.IsTrue(body.isKinematic);
                Assert.AreEqual(RigidbodyInterpolation.Interpolate, body.interpolation);
                Assert.IsInstanceOf<BoxCollider>(platformObject.GetComponent<Collider>());
            }
        }

        // Longest distance crossed in the air by the best known sequences, measured with the current values (slow test BridgeAndStairReachTests).
        private const float LongestJumpMeasured = 22.6f;

        // Highest climb of a wall jump followed by a double jump, measured with the current values.
        private const float HighestClimbMeasured = 7.9f;

        [Test]
        public void TheBridgeGapCannotBeJumpedByAnySequence()
        {
            float gap = Gap("Stabilize Exit", "Bridge Far Platform");

            Assert.GreaterOrEqual(gap, LongestJumpMeasured + 3f);
        }

        [Test]
        public void TheBridgeIsAFragmentedStructureThatFillsTheGapAtTheHeightOfBothBanks()
        {
            var bridge = GameObject.Find("Fragmented Bridge").GetComponent<FragmentedStructure>();
            float minX = float.MaxValue;
            float maxX = float.MinValue;

            foreach (Bounds bounds in OrderedBounds(bridge))
            {
                minX = Mathf.Min(minX, bounds.min.x);
                maxX = Mathf.Max(maxX, bounds.max.x);
                Assert.AreEqual(ColliderTop("Stabilize Exit"), bounds.max.y, 0.01f, "the deck must be flush with the banks");
            }

            Assert.AreEqual(GameObject.Find("Stabilize Exit").GetComponent<Collider>().bounds.max.x, minX, 0.02f);
            Assert.AreEqual(ColliderLeft("Bridge Far Platform"), maxX, 0.02f);
            Assert.AreEqual(0, FragmentedStructureTools.GetWarnings(bridge).Count);
        }

        [Test]
        public void TheBridgeStaysSolidLongEnoughToCrossItCalmlyWithTheSlowestPersonality()
        {
            var bridge = GameObject.Find("Fragmented Bridge").GetComponent<FragmentedStructure>();
            float gap = Gap("Stabilize Exit", "Bridge Far Platform");
            PersonalityDefinition protector = Load("Protector");
            var ability = (StabilizeAbility)Load("Perfectionist").abilities[0];

            float duration = bridge.Stability.ResolveDuration(ability.duration);
            float crossingTime = gap / protector.movementParams.maxRunSpeed;

            Assert.GreaterOrEqual(duration - bridge.Stability.warningTime, crossingTime * 1.5f);
        }

        [Test]
        public void TheBridgeAndTheStairAreInReachOfTheStabilizeFromTheirEdge()
        {
            var ability = (StabilizeAbility)Load("Perfectionist").abilities[0];

            foreach ((string structureName, float standX, float standY) in new[]
            {
                ("Fragmented Bridge", GameObject.Find("Stabilize Exit").GetComponent<Collider>().bounds.max.x - 0.5f, ColliderTop("Stabilize Exit") + 1f),
                ("Fragmented Stair", ColliderLeft("Bridge Far Platform 2") + 0.5f, ColliderTop("Bridge Far Platform 2") + 1f),
            })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                var point = new Vector3(standX, standY, 0f);

                // The wave measures the distance to the reach area, which covers the whole ordered shape.
                Bounds whole = OrderedBounds(structure)[0];
                foreach (Bounds bounds in OrderedBounds(structure))
                {
                    whole.Encapsulate(bounds);
                }

                Assert.LessOrEqual(Mathf.Sqrt(whole.SqrDistance(point)), ability.radius, structureName + " must be found by the Stabilize wave.");
            }
        }

        [Test]
        public void TheStairLeadsToALedgeTooHighForAnySequenceAndEveryStepCanBeClimbed()
        {
            var stair = GameObject.Find("Fragmented Stair").GetComponent<FragmentedStructure>();
            float baseTop = ColliderTop("Bridge Far Platform 2");
            float ledgeTop = ColliderTop("Ledge");

            Assert.GreaterOrEqual(ledgeTop - baseTop, HighestClimbMeasured + 2f);

            float lowestJump = float.MaxValue;
            foreach (string personalityName in new[] { "Perfectionist", "Child", "Protector" })
            {
                lowestJump = Mathf.Min(lowestJump, Load(personalityName).movementParams.jumpHeight);
            }

            var steps = OrderedBounds(stair);
            steps.Sort((a, b) => a.center.x.CompareTo(b.center.x));

            float previousTop = baseTop;
            foreach (Bounds step in steps)
            {
                Assert.Less(step.max.y - previousTop, lowestJump - 0.2f, "every step must be climbable by the weakest jump");
                previousTop = step.max.y;
            }

            Assert.AreEqual(ledgeTop, previousTop, 0.02f, "the last step is flush with the ledge");
        }

        [Test]
        public void TheBridgeAndTheStairFloatBehindAndInFrontOfThePlayPlaneNeverOnIt()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                int behind = 0;

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    Assert.IsFalse(FragmentScatter.TouchesPlayPlane(fragment, structure.Scatter, structure.Floating), structureName + " " + fragment.piece.name);
                    behind += fragment.scatteredPosition.z < 0f ? 1 : 0;
                }

                Assert.GreaterOrEqual(behind, Mathf.RoundToInt(structure.Pieces.Count * structure.Scatter.behindShare), structureName + ": at least the wanted share is behind");
                Assert.AreEqual(0, FragmentedStructureTools.GetWarnings(structure).Count, structureName);
            }
        }

        [Test]
        public void GeneratingTheScatterAgainForTheBridgeAndTheStairChangesNothing()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                var before = new System.Collections.Generic.List<(Vector3, Quaternion)>();
                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    before.Add((fragment.scatteredPosition, fragment.scatteredRotation));
                }

                FragmentedStructureTools.GenerateScatter(structure);

                for (int i = 0; i < before.Count; i++)
                {
                    Assert.AreEqual(before[i].Item1, structure.Pieces[i].scatteredPosition, structureName + " piece " + i);
                    Assert.AreEqual(before[i].Item2, structure.Pieces[i].scatteredRotation, structureName + " piece " + i);
                }
            }
        }

        [Test]
        public void TheBridgeAndTheStairUseColdColorsThatAreNotOrange()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var look = (StabilityLook)new UnityEditor.SerializedObject(GameObject.Find(structureName).GetComponent<FragmentedStructure>()).FindProperty("look").boxedValue;

                foreach (Color color in new[] { look.unstableColor, look.stableColor, look.warningColor })
                {
                    Color.RGBToHSV(color, out float hue, out _, out _);
                    Assert.That(hue, Is.InRange(0.45f, 0.7f), structureName);
                }
            }
        }

        [Test]
        public void ThePiecesOfTheBridgeAndTheStairAreTwoAndAHalfDeepAndCenteredOnThePlayPlane()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    fragment.TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size);
                    Assert.AreEqual(2.5f, size.z, 1e-3f, structureName + " " + fragment.piece.name);
                    Assert.AreEqual(0f, structure.transform.TransformPoint(center).z, 1e-3f, structureName + " " + fragment.piece.name);
                }
            }
        }

        [Test]
        public void ThePiecesOfTheBridgeAndTheStairStayWithinSevenBehindAndThreeInFront()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                Assert.AreEqual(7f, structure.Scatter.maxDepthBehind);
                Assert.AreEqual(3f, structure.Scatter.maxDepthFront);

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    Assert.GreaterOrEqual(fragment.scatteredPosition.z, -7f - 1e-3f, structureName + " " + fragment.piece.name);
                    Assert.LessOrEqual(fragment.scatteredPosition.z, 3f + 1e-3f, structureName + " " + fragment.piece.name);
                }
            }
        }

        [Test]
        public void ThePiecesInFrontOfTheBridgeAndTheStairAreFiveUnitsAwayFromTheNearestCamera()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                float camera = FragmentedStructureTools.FindCameraDistance(structure, structure.Pieces);
                Assert.Less(camera, float.PositiveInfinity, "the room has camera zones");

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    fragment.TryGetLocalBox(out Vector3 localCenter, out Vector3 size);
                    Bounds box = FragmentScatter.BoundsAt(fragment.scatteredPosition, fragment.scatteredRotation, localCenter, size);
                    if (fragment.scatteredPosition.z > 0f)
                    {
                        Assert.LessOrEqual(box.max.z + structure.Floating, camera - 5f + 1e-3f, structureName + " " + fragment.piece.name);
                    }
                }
            }
        }

        [Test]
        public void TheCameraDistanceAroundAStructureComesFromTheZonesOfTheScene()
        {
            var zone = GameObject.Find("Camera Zone Gap 4").GetComponent<ProjectSplit.CameraRig.CameraZone>();
            Rect inside = Rect.MinMaxRect(zone.Area.center.x - 1f, zone.Area.center.y - 1f, zone.Area.center.x + 1f, zone.Area.center.y + 1f);
            Assert.AreEqual(zone.Settings.Distance, FragmentedStructureCamera.NearestDistance(inside));

            var stairZone = GameObject.Find("Camera Zone Stair").GetComponent<ProjectSplit.CameraRig.CameraZone>();
            Rect both = Rect.MinMaxRect(zone.Area.xMax - 1f, 0f, stairZone.Area.xMin + 1f, 1f);
            float nearest = FragmentedStructureCamera.NearestDistance(both);
            Assert.LessOrEqual(nearest, Mathf.Min(zone.Settings.Distance, stairZone.Settings.Distance));
        }

        [Test]
        public void TheBridgeAndTheStairComeTogetherInSixTenthsOfASecond()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                Assert.AreEqual(0.6f, GameObject.Find(structureName).GetComponent<FragmentedStructure>().Stability.settleDuration, 1e-4f, structureName);
            }
        }

        [Test]
        public void TheStairIsMadeOfThinSlabsAtTheSameWalkingHeights()
        {
            var stair = GameObject.Find("Fragmented Stair").GetComponent<FragmentedStructure>();
            Assert.AreEqual(8, stair.Pieces.Count);

            for (int i = 0; i < stair.Pieces.Count; i++)
            {
                stair.Pieces[i].TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size);
                Assert.AreEqual(0.4f, size.y, 0.01f, "step " + (i + 1) + " is a thin slab");
                Assert.AreEqual(2.2f, size.x, 0.01f);
                Assert.AreEqual(2.5f, size.z, 0.01f);
                Assert.AreEqual(1.25f * (i + 1), center.y + size.y * 0.5f, 0.01f, "the walking height of step " + (i + 1) + " is the same as with blocks");
            }
        }

        [Test]
        public void TheGrowthOfTheSpreadIsOneAndAHalfAndNoPieceIsFartherThanFiveUnitsInThePlane()
        {
            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                Assert.AreEqual(1.5f, structure.Scatter.maxSpreadGrowth, 1e-4f, structureName);
                Assert.LessOrEqual(structure.Scatter.maxPlaneDistance, 5f, structureName);

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    float distance = ((Vector2)fragment.scatteredPosition - (Vector2)fragment.orderedPosition).magnitude;
                    Assert.LessOrEqual(distance, 5f + 1e-3f, structureName + " " + fragment.piece.name);
                }
            }
        }

        [Test]
        public void TheStairTurnsItsPiecesByUpToFortyFiveDegrees()
        {
            Assert.AreEqual(45f, GameObject.Find("Fragmented Stair").GetComponent<FragmentedStructure>().Scatter.maxRotation, 1e-4f);
        }

        [Test]
        public void EveryPieceOfTheBridgeAndTheStairIsInViewOfTheCameraOfItsZoneIn16By9()
        {
            var virtualCamera = Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
            var cameraObject = new GameObject("Test Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = virtualCamera.Lens.FieldOfView;
            camera.aspect = 16f / 9f;

            foreach (string structureName in new[] { "Fragmented Bridge", "Fragmented Stair" })
            {
                var structure = GameObject.Find(structureName).GetComponent<FragmentedStructure>();
                Bounds whole = OrderedBounds(structure)[0];
                foreach (Bounds bounds in OrderedBounds(structure))
                {
                    whole.Encapsulate(bounds);
                }

                var zones = Object.FindObjectsByType<ProjectSplit.CameraRig.CameraZone>();
                ProjectSplit.CameraRig.CameraZone zone = null;
                foreach (ProjectSplit.CameraRig.CameraZone candidate in zones)
                {
                    if (candidate.Contains(whole.center) && (zone == null || candidate.Priority > zone.Priority))
                    {
                        zone = candidate;
                    }
                }

                Assert.IsNotNull(zone, structureName + " is inside a camera zone");
                cameraObject.transform.position = new Vector3(whole.center.x, whole.center.y, -zone.Settings.Distance);
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    fragment.piece.localPosition = fragment.scatteredPosition;
                    fragment.piece.localRotation = fragment.scatteredRotation;
                    Bounds box = fragment.piece.GetComponent<Renderer>().bounds;
                    box.Expand(structure.Floating * 2f);
                    Assert.IsTrue(GeometryUtility.TestPlanesAABB(planes, box), structureName + " " + fragment.piece.name + " is out of the view of " + zone.name);
                }
            }

            Object.DestroyImmediate(cameraObject);
        }

        [Test]
        public void TheFarSideOfTheBridgeAndTheLedgeHaveRespawnPoints()
        {
            float farStart = GameObject.Find("Bridge Far Platform").GetComponent<Collider>().bounds.min.x;
            float ledgeStart = GameObject.Find("Ledge").GetComponent<Collider>().bounds.min.x;

            Assert.Greater(GameObject.Find("Respawn Point 8").transform.position.x, farStart);
            Assert.Greater(GameObject.Find("Respawn Point 9").transform.position.x, ledgeStart);
            Assert.IsTrue(GameObject.Find("Respawn Point 8").GetComponent<Collider>().isTrigger);
        }

        [Test]
        public void TheRightWallIsBeyondTheLedge()
        {
            Assert.Greater(GameObject.Find("Wall Right").GetComponent<Collider>().bounds.min.x, GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.x);
        }

        private static bool IsBlocked(PersonalityDefinition personality)
        {
            var center = new Vector3(TunnelCenterX, personality.capsuleHeight * 0.5f, 0f);
            CapsuleCaster.GetCapsulePoints(center, personality.capsuleRadius, personality.capsuleHeight, out Vector3 bottom, out Vector3 top);

            // A hair of clearance above the floor, so the floor itself does not count.
            return Physics.CheckCapsule(bottom + Vector3.up * 0.01f, top, personality.capsuleRadius);
        }
    }
}
