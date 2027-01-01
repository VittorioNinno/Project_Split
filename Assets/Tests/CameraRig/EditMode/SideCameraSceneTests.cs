using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.CameraRig.Editor.Tests
{
    // Checks the camera of the prototype room: its wiring, and that the zones show the far side of every gap.
    public class SideCameraSceneTests
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";
        private const float FarBankMargin = 2f;
        private const float RunUpDistance = 14f;
        private const float RunSpeed = 8f;

        private static readonly float[] ReferenceAspects = { 16f / 9f, 16f / 10f };
        private static readonly float[] WideAspects = { 21f / 9f, 32f / 9f };

        private SideCameraBody cameraBody;
        private readonly List<CameraSimulation> simulations = new List<CameraSimulation>();

        [SetUp]
        public void OpenRoom()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            cameraBody = Object.FindAnyObjectByType<SideCameraBody>();
        }

        [TearDown]
        public void DestroySimulations()
        {
            foreach (CameraSimulation simulation in simulations)
            {
                simulation.Destroy();
            }

            simulations.Clear();
        }

        [Test]
        public void TheCameraIsWiredToTheCharacterAndTheProfile()
        {
            Assert.IsNotNull(cameraBody);
            Assert.IsNotNull(cameraBody.Subject);
            Assert.IsNotNull(cameraBody.Profile);
            Assert.AreEqual(GameObject.Find("Player"), cameraBody.Subject.gameObject);
            Assert.AreEqual(40f, cameraBody.GetComponent<Unity.Cinemachine.CinemachineCamera>().Lens.FieldOfView, 1e-3f, "The camera stays in perspective with a field of view of 40.");
        }

        [Test]
        public void TheRoomHasAZoneForTheWellAndOneForEveryGap()
        {
            foreach (string zoneName in new[] { "Camera Zone Well", "Camera Zone Gap 1", "Camera Zone Gap 2", "Camera Zone Gap 3" })
            {
                CameraZone zone = GameObject.Find(zoneName).GetComponent<CameraZone>();
                Assert.IsNotNull(zone, zoneName);
                Assert.Contains(zone, new List<CameraZone>(cameraBody.Zones), zoneName + " must be listed by the camera.");
            }
        }

        [Test]
        public void EachGapZoneStartsBeforeTheEdgeAndReachesTheFarBank()
        {
            foreach ((string zoneName, float edge, float far) in GapEdges())
            {
                Rect area = GameObject.Find(zoneName).GetComponent<CameraZone>().Area;
                Assert.Less(area.xMin, edge - 5f, zoneName + " must start early enough for the camera to settle.");
                Assert.Greater(area.xMax, far + 1f, zoneName + " must cover the far bank.");
            }
        }

        [Test]
        public void FromTheEdgeOfEveryGapTheOtherBankIsInViewAtTheReferenceShapes()
        {
            foreach ((string zoneName, float edge, float far) in GapEdges())
            {
                foreach (float aspect in ReferenceAspects)
                {
                    foreach (bool running in new[] { false, true })
                    {
                        CameraSimulation simulation = StandAtTheEdge(edge, aspect, running);
                        string context = zoneName + " at aspect " + aspect + (running ? " while running" : " standing");

                        Assert.IsTrue(simulation.IsBodyInView(), "The character must be in view: " + context);
                        Assert.IsTrue(simulation.IsInView(new Vector2(far + FarBankMargin, 0f)), "The far bank must be in view: " + context);
                    }
                }
            }
        }

        [Test]
        public void FromTheEdgeOfEveryGapNothingBreaksOnUltraWideScreens()
        {
            foreach ((string zoneName, float edge, float far) in GapEdges())
            {
                foreach (float aspect in WideAspects)
                {
                    CameraSimulation simulation = StandAtTheEdge(edge, aspect, true);
                    string context = zoneName + " at aspect " + aspect;

                    Assert.IsFalse(float.IsNaN(simulation.Solver.Center.x) || float.IsNaN(simulation.Solver.Center.y), context);
                    Assert.IsTrue(simulation.IsBodyInView(), "The character must be in view: " + context);
                    Assert.IsTrue(simulation.IsInView(new Vector2(far + FarBankMargin, 0f)), "The far bank must be in view: " + context);
                }
            }
        }

        [Test]
        public void FromTheBottomOfTheWellTheWayOutIsInView()
        {
            foreach (float aspect in ReferenceAspects)
            {
                CameraSimulation simulation = NewSimulation(aspect, new Vector3(38f, 0f, 0f));
                simulation.Run(0.1f, _ => ApplyZone(simulation));
                simulation.Velocity = new Vector2(RunSpeed, 0f);
                simulation.Run(1.5f, _ =>
                {
                    simulation.Feet += new Vector3(RunSpeed * CameraSimulation.FrameTime, 0f, 0f);
                    ApplyZone(simulation);
                });

                simulation.Velocity = Vector2.zero;
                simulation.Feet = new Vector3(51.7f, 0f, 0f);
                simulation.Run(4f, _ => ApplyZone(simulation));

                Rect exit = GameObject.Find("Wall Jump Top").GetComponent<Collider>().bounds.ToRect();
                Assert.IsTrue(simulation.IsBodyInView(), "aspect " + aspect);
                Assert.IsTrue(simulation.IsInView(new Vector2(exit.xMin + FarBankMargin, exit.yMax)), "The exit must be in view at aspect " + aspect);
                Assert.IsTrue(simulation.IsInView(new Vector2(GameObject.Find("Wall Jump Left").GetComponent<Collider>().bounds.max.x, 12f)), "The top of the shaft must be in view at aspect " + aspect);
            }
        }

        [Test]
        public void EnteringAZoneChangesTheDistanceGraduallyAndNeverBackwards()
        {
            CameraZone zone = GameObject.Find("Camera Zone Gap 1").GetComponent<CameraZone>();
            CameraSimulation simulation = NewSimulation(CameraSimulation.WideAspect, new Vector3(70f, 0f, 0f));
            simulation.Run(0.1f, _ => ApplyZone(simulation));

            float previous = simulation.Solver.Distance;
            float largestStep = 0f;
            simulation.Feet = new Vector3(zone.Area.center.x, 0f, 0f);
            simulation.Run(3f, _ =>
            {
                ApplyZone(simulation);
                float distance = simulation.Solver.Distance;
                Assert.GreaterOrEqual(distance, previous - 1e-4f, "The distance must not shrink while entering a wider zone.");
                largestStep = Mathf.Max(largestStep, distance - previous);
                previous = distance;
            });

            Assert.AreEqual(zone.Settings.Distance, simulation.Solver.Distance, 0.1f);
            Assert.Less(largestStep, 0.25f, "The distance must change a little at a time.");
        }

        // Each gap: the zone, the edge the character stands on and the near edge of the far bank.
        private static IEnumerable<(string zoneName, float edge, float far)> GapEdges()
        {
            yield return ("Camera Zone Gap 1", MaxX("Floor C"), MinX("Dash Middle Platform"));
            yield return ("Camera Zone Gap 2", MaxX("Dash Middle Platform"), MinX("Dash End Platform"));
            yield return ("Camera Zone Gap 3", MaxX("Dash End Platform"), MinX("Moving Zone Island"));
            yield return ("Camera Zone Gap 4", MaxX("Stabilize Exit"), MinX("Bridge Far Platform"));
        }

        private static float MaxX(string objectName)
        {
            return GameObject.Find(objectName).GetComponent<Collider>().bounds.max.x;
        }

        private static float MinX(string objectName)
        {
            return GameObject.Find(objectName).GetComponent<Collider>().bounds.min.x;
        }

        private CameraSimulation NewSimulation(float aspect, Vector3 feet)
        {
            var simulation = new CameraSimulation(aspect, 2f, cameraBody.Profile);
            simulations.Add(simulation);
            simulation.Feet = feet;
            ApplyZone(simulation);
            simulation.Snap();
            return simulation;
        }

        private void ApplyZone(CameraSimulation simulation)
        {
            simulation.Zone = ZoneSelector.Select(cameraBody.Zones, simulation.State.Center, cameraBody.Profile.DefaultZone);
        }

        // Runs up to the edge of a gap, then stops there or keeps the last running speed.
        private CameraSimulation StandAtTheEdge(float edge, float aspect, bool running)
        {
            const float characterHalfWidth = 0.5f;
            float standingX = edge - characterHalfWidth;
            CameraSimulation simulation = NewSimulation(aspect, new Vector3(standingX - RunUpDistance, 0f, 0f));

            simulation.Velocity = new Vector2(RunSpeed, 0f);
            simulation.Run(RunUpDistance / RunSpeed, _ =>
            {
                simulation.Feet += new Vector3(RunSpeed * CameraSimulation.FrameTime, 0f, 0f);
                ApplyZone(simulation);
            });

            simulation.Feet = new Vector3(standingX, 0f, 0f);
            simulation.Velocity = running ? new Vector2(RunSpeed, 0f) : Vector2.zero;
            simulation.Run(running ? 0.02f : 4f, _ => ApplyZone(simulation));
            return simulation;
        }
    }

    internal static class BoundsExtensions
    {
        public static Rect ToRect(this Bounds bounds)
        {
            return new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);
        }
    }
}
