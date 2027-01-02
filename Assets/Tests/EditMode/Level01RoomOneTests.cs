using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // Checks the measures, the respawns, the hints and the colors of the first room of Level01.
    public class Level01RoomOneTests : Level01SceneFixture
    {
        private const float JumpLimit = 0.75f;
        private const float MaxLostSeconds = 15f;

        private MovementParams perfectionist;
        private JumpPrediction fullJump;

        [SetUp]
        public void LoadPerfectionist()
        {
            perfectionist = LoadMovement("Perfectionist");
            fullJump = JumpTrajectory.Simulate(perfectionist, true, 1f, 0.02f);
        }

        [Test]
        public void NoJumpOfTheRoomIsLongerOrHigherThanThreeQuartersOfTheBest()
        {
            float longest = fullJump.Distance * JumpLimit;
            float highest = fullJump.Height * JumpLimit;

            Assert.LessOrEqual(Gap("Floor Gap Before", "Floor Gap After"), longest, "Gap of the first real void.");
            Assert.LessOrEqual(Gap("Floor Bridge After", "Floor Short Gap After"), longest, "Short gap of the combined section.");
            Assert.LessOrEqual(Gap("Floor Step", "Floor Gap Before"), longest, "Pit.");

            Assert.LessOrEqual(Top("Floor Step") - Top("Floor Start"), highest, "Step.");
            Assert.LessOrEqual(Top("Plateau End") - Top("Floor Combined After"), highest, "Step after the bridge.");
            Assert.LessOrEqual(Top("Floor Step") - Top("Pit Bottom"), highest, "The pit can be climbed out of.");
            Assert.LessOrEqual(Top("Floor Bridge Before") - Top("Safe Bridge Pit Bottom"), highest, "The safe bridge pit can be climbed out of.");
        }

        [Test]
        public void TheBridgesSpanGapsThatCannotBeJumpedAndThePitHasAStair()
        {
            float longest = fullJump.Distance;

            foreach ((string before, string after, string bridge) in new[]
            {
                ("Floor Gap After", "Floor Bridge Before", "Bridge Safe"),
                ("Floor Bridge Before", "Floor Bridge After", "Bridge Void"),
                ("Floor Short Gap After", "Floor Combined After", "Bridge Combined")
            })
            {
                float gap = Gap(before, after);
                Assert.Greater(gap, longest + 1f, bridge + " crosses more than the best jump.");
                Assert.AreEqual(gap, BridgeBounds(bridge).size.x, 0.05f, bridge + " spans exactly the gap.");
            }

            Assert.Less(Top("Pit Stair"), Top("Floor Step"), "The stair of the pit is lower than the edge.");
            Assert.Greater(Top("Pit Stair"), Top("Pit Bottom"));
        }

        [Test]
        public void TheSafeBridgeHasAFloorTheVoidBridgesHaveNot()
        {
            Assert.GreaterOrEqual(Top("Safe Bridge Pit Bottom"), Top("Floor Bridge Before") - 2f);

            var fall = GameObject.Find("Player").GetComponent<FallRespawn>();
            float fallHeight = new SerializedObject(fall).FindProperty("minHeight").floatValue;
            Assert.Less(fallHeight, Top("Floor Bridge After") - 5f, "A void is deep enough to be a real risk.");
        }

        [Test]
        public void OnlyThePerfectionistIsAvailableAtTheStartAndTheEndUnlocksTheChild()
        {
            var roster = Object.FindAnyObjectByType<PersonalityRoster>();
            var start = new SerializedObject(roster).FindProperty("unlockedAtStart");

            Assert.AreEqual(1, start.arraySize);
            Assert.AreEqual("Perfectionist", ((PersonalityDefinition)start.GetArrayElementAtIndex(0).objectReferenceValue).personalityName);

            var point = Find("Unlock Child").GetComponent<PersonalityUnlockPoint>();
            Assert.AreEqual("Child", point.Personality.personalityName);
            Assert.Greater(point.transform.position.x, Left("Plateau End"), "The unlock is on the last plateau.");

            var switcher = GameObject.Find("Player").GetComponent<PersonalitySwitcher>();
            Assert.AreSame(roster, new SerializedObject(switcher).FindProperty("roster").objectReferenceValue);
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
            float fallSeconds = 2f;

            foreach (float voidStart in new[] { Right("Floor Gap Before"), Right("Floor Bridge Before"), Right("Floor Bridge After"), Right("Floor Short Gap After") })
            {
                float respawn = respawns.FindLast(x => x < voidStart);
                Assert.Greater(respawn, 0f, "A respawn exists before the void at " + voidStart);

                float lost = fallSeconds + (voidStart - respawn) / perfectionist.maxRunSpeed;
                Assert.LessOrEqual(lost, MaxLostSeconds, "Dying at the void at " + voidStart + " costs " + lost + " seconds.");
            }
        }

        [Test]
        public void EveryMechanicHasAHintBeforeItsFirstObstacle()
        {
            var zones = new Dictionary<string, ControlHintZone>();
            foreach (ControlHintZone zone in Object.FindObjectsByType<ControlHintZone>())
            {
                if (zone.transform.position.x > Right("Plateau End"))
                {
                    continue;
                }

                zones[zone.ActionName] = zone;
                var serialized = new SerializedObject(zone);
                Assert.IsNotNull(serialized.FindProperty("input").objectReferenceValue, zone.name);
                Assert.IsNotNull(serialized.FindProperty("label").objectReferenceValue, zone.name);
                Assert.IsNotNull(serialized.FindProperty("style").objectReferenceValue, zone.name);
            }

            Assert.AreEqual(4, zones.Count);
            Assert.Less(zones["Move"].transform.position.x, Left("Floor Step"));
            Assert.LessOrEqual(zones["Jump"].GetComponent<Collider>().bounds.max.x, Left("Floor Step") + 0.01f, "The jump hint is just before the first step.");
            Assert.Less(zones["Ability"].GetComponent<Collider>().bounds.max.x, Left("Safe Bridge Pit Bottom"), "The Stabilize hint comes before the safe bridge.");
            Assert.Greater(zones["NextPersonality"].GetComponent<Collider>().bounds.min.x, Left("Plateau End"), "The switch hint comes after the unlock.");
        }

        [Test]
        public void NothingOfTheRoomIsOrange()
        {
            foreach (Renderer renderer in GameObject.Find("Level 01").GetComponentsInChildren<Renderer>())
            {
                Material material = renderer.sharedMaterial;
                Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                Color.RGBToHSV(color, out float hue, out float saturation, out _);

                bool orange = hue > 0.03f && hue < 0.14f && saturation > 0.5f;
                Assert.IsFalse(orange, renderer.name + " is orange, a color kept for what can be broken.");
            }
        }

        [Test]
        public void TheCameraShowsBothEndsOfEveryBridgeFromTheEdge()
        {
            foreach ((string floor, string bridge) in new[] { ("Floor Bridge Before", "Bridge Void"), ("Floor Short Gap After", "Bridge Combined") })
            {
                Bounds bounds = BridgeBounds(bridge);
                var edge = new Vector2(Right(floor) - 0.5f, Top(floor) + 1f);

                Assert.IsTrue(CameraShows(edge, bounds), bridge + " is in view from its edge.");
            }
        }
    }
}
