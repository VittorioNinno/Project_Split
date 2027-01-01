using NUnit.Framework;
using UnityEngine;

namespace ProjectSplit.CameraRig.Editor.Tests
{
    // One test for each rule of the side camera that does not need the scene.
    public class SideCameraBehaviourTests
    {
        private CameraSimulation simulation;

        [SetUp]
        public void SetUp()
        {
            simulation = new CameraSimulation();
            simulation.Snap();
        }

        [TearDown]
        public void TearDown()
        {
            simulation.Destroy();
        }

        private float LookOffset => simulation.Solver.Center.x - simulation.Feet.x;

        [Test]
        public void ShowsMoreSpaceInTheDirectionOfMovement()
        {
            simulation.RunAlong(8f, 3f);
            Assert.Greater(LookOffset, 1.5f, "Moving right must show more space on the right.");

            simulation.RunAlong(-8f, 4f);
            Assert.Less(LookOffset, -1.5f, "Moving left must show more space on the left.");
        }

        [Test]
        public void TurningAroundMovesTheViewWithoutJumps()
        {
            simulation.RunAlong(8f, 3f);
            float previousX = simulation.Solver.Center.x;
            simulation.RunAlong(8f, 1f / 60f);
            float previousStep = simulation.Solver.Center.x - previousX;
            previousX = simulation.Solver.Center.x;
            float largestChangeOfSpeed = 0f;
            simulation.Velocity = new Vector2(-8f, 0f);

            simulation.Run(3f, time =>
            {
                simulation.Feet += new Vector3(-8f * CameraSimulation.FrameTime, 0f, 0f);
                float step = simulation.Solver.Center.x - previousX;
                if (time > 0f)
                {
                    largestChangeOfSpeed = Mathf.Max(largestChangeOfSpeed, Mathf.Abs(step - previousStep));
                    previousStep = step;
                }

                previousX = simulation.Solver.Center.x;
            });

            Assert.Less(largestChangeOfSpeed, 0.08f, "The camera must change speed gradually when the character turns.");
            Assert.Less(LookOffset, -1.5f, "After the turn the view must be on the other side.");
        }

        [Test]
        public void ABriefOppositeTapDoesNotTurnTheView()
        {
            simulation.RunAlong(8f, 3f);
            float before = LookOffset;

            simulation.RunAlong(-8f, 0.05f);
            simulation.RunAlong(8f, 1f);

            Assert.Greater(LookOffset, before * 0.8f);
        }

        [Test]
        public void JumpsInsideTheBandDoNotMoveTheView()
        {
            simulation.Run(2f);
            float before = simulation.Solver.Center.y;
            float largestChange = 0f;

            simulation.Grounded = false;
            simulation.Run(1.2f, time =>
            {
                float height = 3.2f * Mathf.Sin(time / 1.2f * Mathf.PI);
                simulation.Feet = new Vector3(simulation.Feet.x, height, 0f);
                simulation.Velocity = new Vector2(0f, 3.2f * Mathf.PI / 1.2f * Mathf.Cos(time / 1.2f * Mathf.PI));
                largestChange = Mathf.Max(largestChange, Mathf.Abs(simulation.Solver.Center.y - before));
            });

            Assert.Less(largestChange, 0.05f);
        }

        [Test]
        public void LandingAtAnotherHeightMovesTheView()
        {
            simulation.Run(1f);
            float before = simulation.Solver.Center.y;

            simulation.Grounded = false;
            simulation.Feet = new Vector3(0f, 4f, 0f);
            simulation.Run(0.3f);
            simulation.Grounded = true;
            simulation.Run(3f);

            Assert.AreEqual(before + 4f, simulation.Solver.Center.y, 0.2f);
        }

        [Test]
        public void LeavingTheCentralBandMovesTheView()
        {
            simulation.Run(1f);
            float before = simulation.Solver.Center.y;

            simulation.Grounded = false;
            simulation.Velocity = Vector2.zero;
            simulation.Feet = new Vector3(0f, 9f, 0f);
            simulation.Run(3f);

            Assert.Greater(simulation.Solver.Center.y, before + 4f, "Rising far above the band must move the view up.");
            Assert.IsTrue(simulation.IsBodyInView());
        }

        [Test]
        public void FallingShowsWhatIsBelow()
        {
            simulation.Grounded = false;
            simulation.Velocity = new Vector2(0f, -22f);
            float startHeight = 10f;
            simulation.Feet = new Vector3(0f, startHeight, 0f);
            simulation.Snap();
            simulation.Grounded = false;

            simulation.Run(1.2f, _ => simulation.Feet -= new Vector3(0f, 22f * CameraSimulation.FrameTime, 0f));

            float feetOnScreen = simulation.Feet.y - simulation.Solver.Center.y;
            Assert.Less(feetOnScreen, -simulation.VisibleHeight * 0.2f, "The feet must be low in the view so the space below shows.");
            Assert.IsTrue(simulation.IsBodyInView());
        }

        [Test]
        public void ACameraThatJustJumpedDoesNotLookDown()
        {
            simulation.Run(1f);
            float before = simulation.Solver.Center.y;
            float lowest = before;

            simulation.Grounded = false;
            simulation.Run(1f, time =>
            {
                float height = 3.2f * Mathf.Sin(time * Mathf.PI);
                simulation.Feet = new Vector3(0f, height, 0f);
                simulation.Velocity = new Vector2(0f, 3.2f * Mathf.PI * Mathf.Cos(time * Mathf.PI));
                lowest = Mathf.Min(lowest, simulation.Solver.Center.y);
            });

            Assert.Greater(lowest, before - 0.05f);
        }

        [Test]
        public void ADashKeepsTheWholeBodyInViewAtEveryScreenShape()
        {
            foreach (float aspect in new[] { 16f / 10f, 16f / 9f, 21f / 9f, 32f / 9f })
            {
                var wide = new CameraSimulation(aspect);
                wide.Snap();
                wide.Velocity = new Vector2(18f, 0f);
                wide.Run(1.5f, _ =>
                {
                    wide.Feet += new Vector3(18f * CameraSimulation.FrameTime, 0f, 0f);
                    Assert.IsTrue(wide.IsBodyInView(), "The body left the view at aspect " + aspect);
                });
                wide.Destroy();
            }
        }

        [Test]
        public void ADashVeryFastStillKeepsTheBodyInView()
        {
            simulation.Velocity = new Vector2(60f, 0f);
            simulation.Run(1f, _ =>
            {
                simulation.Feet += new Vector3(60f * CameraSimulation.FrameTime, 0f, 0f);
                Assert.IsTrue(simulation.IsBodyInView());
            });
        }

        [Test]
        public void TheCameraStaysSmoothDuringADash()
        {
            simulation.RunAlong(8f, 2f);
            simulation.Velocity = new Vector2(18f, 0f);

            float previous = simulation.Solver.Center.x;
            simulation.RunAlong(8f, 1f / 60f);
            float previousStep = simulation.Solver.Center.x - previous;
            previous = simulation.Solver.Center.x;
            float largestChangeOfSpeed = 0f;
            simulation.Velocity = new Vector2(18f, 0f);

            simulation.Run(0.8f, time =>
            {
                simulation.Feet += new Vector3(18f * CameraSimulation.FrameTime, 0f, 0f);
                float step = simulation.Solver.Center.x - previous;
                if (time > 0f)
                {
                    largestChangeOfSpeed = Mathf.Max(largestChangeOfSpeed, Mathf.Abs(step - previousStep));
                    previousStep = step;
                }

                previous = simulation.Solver.Center.x;
            });

            Assert.Less(largestChangeOfSpeed, 0.08f, "The speed of the camera must not change abruptly.");
        }

        [Test]
        public void TheSafetyMarginBendsGraduallyWithoutAKnockAtTheLimit()
        {
            const float limit = 6f;
            const float step = 0.001f;
            float previous = SoftLimit.Apply(0f, limit, 0.3f);
            float previousSlope = 1f;

            for (float value = step; value < 30f; value += step)
            {
                float current = SoftLimit.Apply(value, limit, 0.3f);
                float slope = (current - previous) / step;

                Assert.LessOrEqual(current, limit, "The limit is never passed.");
                Assert.GreaterOrEqual(slope, -1e-3f, "The result never goes back.");
                Assert.LessOrEqual(slope, 1f + 1e-2f, "The result never moves faster than the input.");
                Assert.Less(Mathf.Abs(slope - previousSlope), 0.02f, "The slope changes gradually, with no corner at " + value);

                previous = current;
                previousSlope = slope;
            }

            Assert.AreEqual(2f, SoftLimit.Apply(2f, limit, 0.3f), 1e-6f, "Below the soft range nothing changes.");
            Assert.AreEqual(-SoftLimit.Apply(9f, limit, 0.3f), SoftLimit.Apply(-9f, limit, 0.3f), 1e-6f);
        }

        [Test]
        public void AVerticalPlatformIsFollowedContinuously()
        {
            simulation.Run(1f);
            float startHeight = simulation.Solver.Center.y;
            float previous = startHeight;
            float largestStep = 0f;

            simulation.Velocity = new Vector2(0f, 3f);
            simulation.Run(4f, _ =>
            {
                simulation.Feet += new Vector3(0f, 3f * CameraSimulation.FrameTime, 0f);
                largestStep = Mathf.Max(largestStep, Mathf.Abs(simulation.Solver.Center.y - previous));
                previous = simulation.Solver.Center.y;
            });

            float expected = startHeight + 12f;
            Assert.AreEqual(expected, simulation.Solver.Center.y, 2f, "The camera must keep up with the platform.");
            Assert.Less(largestStep, 0.1f, "The camera must move every frame, with no jump.");
        }

        [Test]
        public void TheSwayOfAnUnstablePlatformDoesNotMoveTheView()
        {
            simulation.Run(1f);
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            simulation.Run(10f, time =>
            {
                float sway = 0.4f * Mathf.Sin(time * 2f * Mathf.PI * 0.8f) + 0.15f * Mathf.Sin(time * 5.3f);
                simulation.Feet = new Vector3(simulation.Feet.x, sway, 0f);
                lowest = Mathf.Min(lowest, simulation.Solver.Center.y);
                highest = Mathf.Max(highest, simulation.Solver.Center.y);
            });

            Assert.Less(highest - lowest, 0.01f);
        }

        [Test]
        public void TheCameraFollowsTheFeetSoAnotherBodyHeightDoesNotMoveIt()
        {
            var tall = new CameraSimulation(CameraSimulation.WideAspect, 2.6f);
            var small = new CameraSimulation(CameraSimulation.WideAspect, 1.2f);
            tall.Snap();
            small.Snap();

            tall.RunAlong(6f, 1f);
            small.RunAlong(6f, 1f);

            Assert.AreEqual(small.Solver.Center.x, tall.Solver.Center.x, 1e-4f);
            Assert.AreEqual(small.Solver.Center.y, tall.Solver.Center.y, 1e-4f);

            float before = tall.Solver.Center.y;
            tall.BodyHeight = 1.2f;
            tall.Run(0.1f);
            Assert.AreEqual(before, tall.Solver.Center.y, 1e-3f, "Switching personality must not make the camera jump.");

            tall.Destroy();
            small.Destroy();
        }

        [Test]
        public void AfterARespawnTheCameraIsPlacedAtOnce()
        {
            simulation.RunAlong(8f, 5f);
            Vector2 farAway = simulation.Solver.Center;

            simulation.Velocity = Vector2.zero;
            simulation.Feet = new Vector3(-200f, 3f, 0f);
            simulation.Snap();

            Assert.Less(Mathf.Abs(simulation.Solver.Center.x - simulation.Feet.x), 1f, "The camera must not travel from " + farAway.x);
            Assert.IsTrue(simulation.IsBodyInView());
        }
    }
}
