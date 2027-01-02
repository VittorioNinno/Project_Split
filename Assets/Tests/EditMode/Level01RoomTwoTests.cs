using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ProjectSplit.CameraRig;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks the measures, the respawns, the hints and the camera of the second room of Level01, the tunnel.
    public class Level01RoomTwoTests : Level01SceneFixture
    {
        private const float JumpLimit = 0.75f;
        private const float MaxLostSeconds = 15f;
        private const float FallSeconds = 2f;

        private PersonalityDefinition perfectionist;
        private PersonalityDefinition child;
        private DoubleJumpAbility doubleJump;
        private WallJumpAbility wallJump;
        private DoubleJumpFlight bestFlight;

        [SetUp]
        public void LoadPersonalities()
        {
            perfectionist = LoadPersonality("Perfectionist");
            child = LoadPersonality("Child");
            doubleJump = AssetDatabase.LoadAssetAtPath<DoubleJumpAbility>("Assets/Data/Abilities/DoubleJump.asset");
            wallJump = AssetDatabase.LoadAssetAtPath<WallJumpAbility>("Assets/Data/Abilities/WallJump.asset");
            bestFlight = DoubleJumpFlight.Measure(child.movementParams, doubleJump.jumpHeight, float.PositiveInfinity);
        }

        [Test]
        public void TheWallOfTheFirstRoomIsOpenAndTheFloorContinues()
        {
            Assert.IsNull(GameObject.Find("Wall Right"), "The final wall of room one is removed.");
            Assert.AreEqual(Right("Plateau End"), Left("Floor Tunnel"), 0.001f);
            Assert.AreEqual(Top("Plateau End"), Top("Floor Tunnel"), 0.001f);
        }

        [Test]
        public void TheTunnelIsLowSafeAndOnlyTheChildFitsInIt()
        {
            float height = Bottom("Tunnel Ceiling") - Top("Floor Tunnel");
            Assert.AreEqual(1.5f, height, 0.001f, "Height of the tunnel.");
            Assert.AreEqual(6f, Right("Tunnel Ceiling") - Left("Tunnel Ceiling"), 0.001f, "Length of the tunnel.");

            Assert.Less(child.capsuleHeight, height, "The Child walks through.");
            Assert.Greater(perfectionist.capsuleHeight, height, "The Perfectionist does not fit.");
            Assert.Less(Right("Floor Tunnel") - Left("Floor Tunnel"), 40f);
            Assert.Greater(Left("Tunnel Ceiling"), Left("Floor Tunnel"), "The floor goes on before and after the tunnel.");
            Assert.Greater(Right("Floor Tunnel"), Right("Tunnel Ceiling"));
        }

        [Test]
        public void TheHighStepNeedsTheDoubleJumpAndItsBottomIsSafe()
        {
            float step = Top("Floor Step Up") - Top("Floor Tunnel");
            JumpPrediction single = JumpTrajectory.Simulate(child.movementParams, true, 1f, 0.02f);

            Assert.AreEqual(3.7f, step, 0.001f);
            Assert.Greater(step, single.Height, "A single jump of the Child is not enough.");
            Assert.LessOrEqual(step, bestFlight.Height * JumpLimit, "The double jump needs no more than three quarters of its best.");
            Assert.AreEqual(Right("Floor Tunnel"), Left("Floor Step Up"), 0.001f, "The foot of the step is solid ground.");
        }

        [Test]
        public void TheGapOfSevenNeedsTheDoubleJump()
        {
            float gap = Gap("Floor Step Up", "Floor After Gap Seven");
            JumpPrediction single = JumpTrajectory.Simulate(child.movementParams, true, 1f, 0.02f);
            float reach = bestFlight.Duration * child.movementParams.maxRunSpeed;

            Assert.AreEqual(7f, gap, 0.001f);
            Assert.Greater(gap, single.Distance, "A single jump of the Child does not reach.");
            Assert.LessOrEqual(gap, reach * JumpLimit, "The double jump needs no more than three quarters of its best.");
            Assert.AreEqual(Top("Floor Step Up"), Top("Floor After Gap Seven"), 0.001f);
        }

        [Test]
        public void TheWellIsSafeAndNeedsTheWallJump()
        {
            float clear = Left("Well Wall Right") - Right("Well Wall Left");
            float height = Top("Well Wall Right") - Top("Floor After Gap Seven");
            float doorway = Bottom("Well Wall Left") - Top("Floor After Gap Seven");

            Assert.AreEqual(3.5f, clear, 0.001f, "Distance between the walls.");
            Assert.AreEqual(5.5f, height, 0.001f, "Height of the well.");
            Assert.GreaterOrEqual(doorway, perfectionist.capsuleHeight + 0.2f, "The entrance is walked through without hitting the head.");
            Assert.Greater(height, bestFlight.Height, "The double jump alone does not get out of the well.");
            Assert.Greater(clear, 2f * child.capsuleRadius, "The Child fits between the walls.");
            Assert.GreaterOrEqual(Top("Well Wall Left"), Top("Well Wall Right") + 3f, "The walls are tall enough to bounce on.");
            Assert.LessOrEqual(Left("Floor After Gap Seven"), Left("Well Wall Left"), "The floor of the well is solid: a miss is retried at once.");
            Assert.GreaterOrEqual(Right("Floor After Gap Seven"), Left("Well Wall Right") - 0.001f);
            Assert.Less(wallJump.jumpHeight, height, "A single wall jump is not enough.");
        }

        [Test]
        public void TheShortBridgeHasALowCeilingThatStopsTheChildButNotThePerfectionist()
        {
            float gap = Gap("Well Wall Right", "Floor Bridge After Short");
            float clearance = Bottom("Bridge Ceiling") - Top("Well Wall Right");
            float freeHeight = clearance - child.capsuleHeight;
            DoubleJumpFlight capped = DoubleJumpFlight.Measure(child.movementParams, doubleJump.jumpHeight, freeHeight);
            MovementParams movement = child.movementParams;
            float reach = (capped.Duration + movement.coyoteTime) * movement.maxRunSpeed + child.capsuleRadius;

            Assert.AreEqual(gap, BridgeBounds("Bridge Short").size.x, 0.05f, "The bridge spans exactly the gap.");
            Assert.AreEqual(Top("Well Wall Right"), BridgeBounds("Bridge Short").max.y, 0.05f, "The bridge is level with the floor.");
            Assert.Less(gap, Gap("Floor Bridge Before", "Floor Bridge After"), "The bridge is shorter than the long one of room one.");
            Assert.GreaterOrEqual(clearance, perfectionist.capsuleHeight + 0.2f, "The Perfectionist walks under the ceiling.");
            Assert.Less(reach, gap - 1f, "The Child cannot jump across even with the double jump: " + reach + " against " + gap);
            Assert.Less(Left("Bridge Ceiling"), Right("Well Wall Right") - 1f, "The ceiling starts before the edge.");
            Assert.Greater(Right("Bridge Ceiling"), Left("Floor Bridge After Short") + 1f, "The ceiling ends after the edge.");
        }

        [Test]
        public void TheCombinedSectionHasAGapATunnelAndAWellWithAVoid()
        {
            float gap = Gap("Floor Bridge After Short", "Floor Combined Gap After");
            float tunnelHeight = Bottom("Combined Tunnel Ceiling") - Top("Floor Combined Gap After");
            float clear = Left("Combined Well Wall Right") - Right("Combined Tunnel Ceiling");
            float height = Top("Combined Well Wall Right") - Top("Floor Combined Gap After");
            float reach = bestFlight.Duration * child.movementParams.maxRunSpeed;

            Assert.AreEqual(7f, gap, 0.001f);
            Assert.LessOrEqual(gap, reach * JumpLimit);
            Assert.AreEqual(1.5f, tunnelHeight, 0.001f);
            Assert.AreEqual(6f, Right("Combined Tunnel Ceiling") - Left("Combined Tunnel Ceiling"), 0.001f);
            Assert.AreEqual(3.5f, clear, 0.001f, "Distance between the walls of the well.");
            Assert.AreEqual(5.5f, height, 0.001f, "Height of the well.");
            Assert.Greater(height, bestFlight.Height, "The double jump alone does not get out of the well.");
            Assert.Less(Right("Floor Combined Gap After"), Left("Combined Well Wall Right") - 1f, "There is a void at the bottom of the well.");
            Assert.GreaterOrEqual(Right("Floor Combined Gap After"), Right("Combined Tunnel Ceiling"), "The tunnel opens on solid floor.");
        }

        [Test]
        public void NoJumpOfTheIntendedPathIsLongerOrHigherThanThreeQuartersOfTheBest()
        {
            // The wall jump goes from wall to wall: the distance to cover is the clear space, and it is short.
            float sideways = Left("Well Wall Right") - Right("Well Wall Left") - 2f * child.capsuleRadius;
            JumpPrediction single = JumpTrajectory.Simulate(child.movementParams, true, 1f, 0.02f);
            Assert.LessOrEqual(sideways, single.Distance * JumpLimit);

            float fromTheLedge = Left("Combined Well Wall Right") - Right("Floor Combined Gap After") - child.capsuleRadius;
            Assert.LessOrEqual(fromTheLedge, single.Distance * JumpLimit);
        }

        [Test]
        public void EveryVoidHasARespawnBeforeItThatCostsLessThanFifteenSeconds()
        {
            var respawns = new List<float>();
            foreach (RespawnPoint point in Object.FindObjectsByType<RespawnPoint>())
            {
                respawns.Add(point.transform.position.x);
            }

            respawns.Sort();
            float slowest = perfectionist.movementParams.maxRunSpeed;

            foreach (string floor in new[] { "Floor Step Up", "Well Wall Right", "Floor Bridge After Short", "Floor Combined Gap After" })
            {
                float voidStart = Right(floor);
                float respawn = respawns.FindLast(x => x < voidStart);
                Assert.Greater(respawn, Right("Plateau End"), "A respawn of the room exists before the void after " + floor);

                float lost = FallSeconds + (voidStart - respawn) / slowest;
                Assert.LessOrEqual(lost, MaxLostSeconds, "Dying after " + floor + " costs " + lost + " seconds.");
            }

            foreach (float x in respawns)
            {
                Assert.IsTrue(x < Right("Wall Right Room 2"), "Every respawn is inside the level.");
            }
        }

        [Test]
        public void OnlyTheDoubleJumpHasANewHintAndTheWallJumpHasNone()
        {
            var zones = new List<ControlHintZone>(Object.FindObjectsByType<ControlHintZone>());
            Assert.AreEqual(5, zones.Count, "The four hints of room one and the double jump.");

            ControlHintZone doubleJumpHint = Find("Hint Double Jump").GetComponent<ControlHintZone>();
            Assert.AreEqual("Jump", doubleJumpHint.ActionName);
            Assert.AreEqual(2, new SerializedObject(doubleJumpHint).FindProperty("requiredPresses").intValue);
            Assert.LessOrEqual(doubleJumpHint.GetComponent<Collider>().bounds.max.x, Left("Floor Step Up") + 0.01f, "The hint comes before the step.");
            Assert.Greater(doubleJumpHint.GetComponent<Collider>().bounds.min.x, Right("Tunnel Ceiling") - 0.01f, "The hint is after the tunnel.");

            foreach (ControlHintZone zone in zones)
            {
                Bounds area = zone.GetComponent<Collider>().bounds;
                bool inWell = area.max.x > Left("Well Wall Left") && area.min.x < Right("Well Wall Right");
                Assert.IsFalse(inWell, zone.name + " is in a well: the wall jump uses the jump key and the shape of the well explains it.");
            }
        }

        [Test]
        public void TheProtectorIsUnlockedAtTheEndOfTheRoomOnlyOnceTheWellIsClimbed()
        {
            PersonalityUnlockPoint point = Find("Unlock Protector").GetComponent<PersonalityUnlockPoint>();
            Assert.AreEqual("Protector", point.Personality.personalityName);
            Assert.Greater(point.transform.position.x, Left("Combined Well Wall Right"), "The point is on the top of the last well.");
            Assert.Greater(point.transform.position.y, Top("Combined Well Wall Right"));

            var roster = Object.FindAnyObjectByType<PersonalityRoster>();
            Assert.AreEqual(1, new SerializedObject(roster).FindProperty("unlockedAtStart").arraySize);
        }

        [Test]
        public void NothingOfTheRoomIsOrangeAndEveryCameraZoneIsInTheBody()
        {
            var listed = new List<CameraZone>(Object.FindAnyObjectByType<SideCameraBody>().Zones);
            var all = new List<CameraZone>(Object.FindObjectsByType<CameraZone>());

            Assert.AreEqual(all.Count, listed.Count, "Every zone of the scene is in the list of the camera.");
            foreach (CameraZone zone in all)
            {
                CollectionAssert.Contains(listed, zone, zone.name);
            }

            foreach (Renderer renderer in Find("Room 2 Tunnel").GetComponentsInChildren<Renderer>())
            {
                Color color = renderer.sharedMaterial.HasProperty("_BaseColor") ? renderer.sharedMaterial.GetColor("_BaseColor") : renderer.sharedMaterial.color;
                Color.RGBToHSV(color, out float hue, out float saturation, out _);
                Assert.IsFalse(hue > 0.03f && hue < 0.14f && saturation > 0.5f, renderer.name + " is orange.");
            }
        }

        [Test]
        public void TheCameraShowsWhatTheChallengeAsksToSeeFromWhereItStarts()
        {
            float step = Top("Floor Step Up");
            Assert.IsTrue(CameraShows(new Vector2(Right("Floor Step Up") - 0.5f, step + 1f), Area(Left("Floor After Gap Seven"), Left("Floor After Gap Seven") + 3f, step, step + 2f)), "Landing of the gap of seven.");

            float floor = Top("Floor After Gap Seven");
            float top = Top("Well Wall Right");
            Assert.IsTrue(CameraShows(new Vector2(Left("Well Wall Left") - 1f, floor + 1f), Area(Left("Well Wall Left"), Left("Well Wall Right") + 1f, floor, top + 2f)), "The whole well from its entrance.");
            Assert.IsTrue(CameraShows(new Vector2((Right("Well Wall Left") + Left("Well Wall Right")) * 0.5f, floor + 1f), Area(Right("Well Wall Left"), Left("Well Wall Right"), floor, top + 2f)), "The exit from the floor of the well.");

            float bridgeFloor = Top("Well Wall Right");
            Bounds bridge = BridgeBounds("Bridge Short");
            Assert.IsTrue(CameraShows(new Vector2(Right("Well Wall Right") - 0.5f, bridgeFloor + 1f), Area(bridge.min.x, Left("Floor Bridge After Short") + 2f, bridgeFloor - 1f, bridgeFloor + 2f)), "The short bridge from its edge.");

            float combinedFloor = Top("Floor Combined Gap After");
            Assert.IsTrue(CameraShows(new Vector2(Right("Floor Bridge After Short") - 0.5f, combinedFloor + 1f), Area(Left("Floor Combined Gap After"), Left("Floor Combined Gap After") + 3f, combinedFloor, combinedFloor + 2f)), "Landing of the second gap.");

            float ledge = Right("Floor Combined Gap After");
            float wallTop = Top("Combined Well Wall Right");
            Assert.IsTrue(CameraShows(new Vector2(ledge - 0.5f, combinedFloor + 1f), Area(Right("Combined Tunnel Ceiling"), Left("Combined Well Wall Right") + 1f, combinedFloor - 2f, wallTop + 2f)), "The well with the void from the ledge.");
        }
    }
}
