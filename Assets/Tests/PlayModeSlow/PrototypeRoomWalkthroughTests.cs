using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Plays the real prototype room from the start position to the end platform with the real personalities.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class PrototypeRoomWalkthroughTests : PersonalityTestFixture
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";

        // Steps the jump button is held to reach the full height of a jump.
        private const int JumpHoldSteps = 20;

        private PersonalityDefinition[] personalities;
        private CharacterAbilities abilities;

        [UnityTest, Timeout(600000)]
        public IEnumerator TheRoomCanBePlayedFromTheStartToTheEnd()
        {
            yield return LoadRoom();

            yield return WalkToTheTunnel();
            yield return CrossTheTunnel();
            yield return ClimbTheWell();
            yield return BreakTheBarrier();
            yield return CrossTheFirstGap();
            yield return CrossTheSecondGap();
            Assert.Greater(body.position.x, 140.5f, "The character must stand on the end platform.");

            yield return RideTheMovingPlatforms();
            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(6f, FeetHeight(), 0.3f, "The character must stand on the high ledge.");

            yield return CrossTheUnstablePlatforms();

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(10f, FeetHeight(), 0.3f, "The character must stand on the last ledge.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPersonalityCrossesTheStabilizedBridgeCalmly()
        {
            yield return LoadRoom();

            foreach (PersonalityDefinition crossing in personalities)
            {
                yield return StabilizeTheBridge();
                var bridge = GameObject.Find("Fragmented Bridge").GetComponent<FragmentedStructure>();
                float farStart = GameObject.Find("Bridge Far Platform").GetComponent<Collider>().bounds.min.x;

                Assert.IsTrue(personalityBody.TrySwitchTo(crossing));
                yield return Walk(farStart + 3f);

                Assert.IsTrue(motor.IsGrounded, crossing.personalityName);
                Assert.AreEqual(10f, FeetHeight(), 0.3f, crossing.personalityName + " must stand on the far side.");
                Assert.Greater(body.position.x, farStart, crossing.personalityName);
                Assert.Greater(bridge.StableTimeLeft, 3f, crossing.personalityName + " must cross with time to spare.");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheBridgeCannotBeCrossedWithoutStabilizing()
        {
            yield return LoadRoom();
            yield return PlaceOnTheBridgeEdge();

            var bridge = GameObject.Find("Fragmented Bridge").GetComponent<FragmentedStructure>();
            Assert.IsFalse(bridge.IsSolid);

            yield return Walk(GameObject.Find("Bridge Far Platform").GetComponent<Collider>().bounds.min.x + 3f);
            Assert.Less(body.position.x, GameObject.Find("Bridge Far Platform").GetComponent<Collider>().bounds.min.x, "Without the bridge the character falls in the gap.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheStabilizedStairIsClimbedToTheLedge()
        {
            yield return LoadRoom();

            var stair = GameObject.Find("Fragmented Stair").GetComponent<FragmentedStructure>();
            float stairStart = GameObject.Find("Bridge Far Platform 2").GetComponent<Collider>().bounds.min.x;
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;

            motor.Teleport(new Vector3(stairStart - 6f, 10f + personalityBody.Current.capsuleHeight * 0.5f + 0.05f, 0f));
            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return PositionAt(stairStart - 4f);
            yield return UseAbility();
            yield return StepsUntil(() => stair.IsSolid, 200);
            Assert.IsTrue(stair.IsSolid);

            yield return ClimbSteps(stairStart, 2.2f, 8);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(ledgeTop, FeetHeight(), 0.3f, "The character must stand on the ledge.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheLedgeCannotBeReachedWithoutTheStair()
        {
            yield return LoadRoom();

            float stairStart = GameObject.Find("Bridge Far Platform 2").GetComponent<Collider>().bounds.min.x;
            motor.Teleport(new Vector3(stairStart - 2f, 10f + personalityBody.Current.capsuleHeight * 0.5f + 0.05f, 0f));
            yield return StepsUntil(() => motor.IsGrounded, 100);

            yield return Walk(stairStart + 6f, new RunJump(stairStart - 1f, 25));

            Assert.Less(FeetHeight(), 12f, "The ledge is out of reach while the stair is scattered.");
        }

        // Runs up a row of steps, jumping from the ground a little before each riser.
        private IEnumerator ClimbSteps(float firstRiser, float stepWidth, int stepCount)
        {
            float radius = personalityBody.Current.capsuleRadius;
            int nextStep = 0;
            float end = firstRiser + stepWidth * stepCount + 2f;

            int holdLeft = 0;

            Stick(1f);
            for (int frame = 0; frame < 1500 && body.position.x < end; frame++)
            {
                if (holdLeft == 0 && nextStep < stepCount && motor.IsGrounded && body.position.x + radius + 0.6f >= firstRiser + stepWidth * nextStep)
                {
                    holdLeft = JumpHoldSteps;
                    nextStep++;
                }

                Button(holdLeft > 0);
                holdLeft = Mathf.Max(holdLeft - 1, 0);
                yield return Steps(1);
            }

            Button(false);
            Stick(0f);
            yield return Steps(20);
        }

        private IEnumerator PlaceOnTheBridgeEdge()
        {
            float edge = GameObject.Find("Stabilize Exit").GetComponent<Collider>().bounds.max.x;
            motor.Teleport(new Vector3(edge - 3f, 10f + personalityBody.Current.capsuleHeight * 0.5f + 0.05f, 0f));
            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return PositionAt(edge - 0.6f);
        }

        // Goes back to the near bank as Perfectionist and waits until the bridge is solid.
        private IEnumerator StabilizeTheBridge()
        {
            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            var bridge = GameObject.Find("Fragmented Bridge").GetComponent<FragmentedStructure>();
            yield return StepsUntil(() => bridge.State == StabilityState.Unstable, 2000);
            yield return PlaceOnTheBridgeEdge();
            yield return StepsUntil(() => abilities.Stabilize.CooldownLeft <= 0f, 100);
            yield return UseAbility();
            yield return StepsUntil(() => bridge.IsSolid, 200);
            Assert.IsTrue(bridge.IsSolid);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheBarrierAndTheGapsAreReachedWithoutClimbingTheWell()
        {
            yield return LoadRoom();

            yield return WalkToTheTunnel();
            yield return CrossTheTunnel();
            yield return WalkUnderTheWell();
            yield return BreakTheBarrier();
            yield return CrossTheFirstGap();
            yield return CrossTheSecondGap();
            Assert.Greater(body.position.x, 140.5f);

            yield return RideTheMovingPlatforms();
            Assert.IsTrue(motor.IsGrounded);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPersonalityWalksUnderTheWell()
        {
            yield return LoadRoom();

            foreach (PersonalityDefinition personality in personalities)
            {
                Assert.IsTrue(personalityBody.TrySwitchTo(personality), "Cannot switch to " + personality.personalityName);
                motor.Teleport(new Vector3(46f, personality.capsuleHeight * 0.5f + 0.03f, 0f));
                yield return Steps(20);

                Stick(1f);
                yield return StepsUntil(() => body.position.x > 58f, 400);
                Stick(0f);

                Assert.Greater(body.position.x, 58f, personality.personalityName + " must walk under the well.");
            }
        }

        // The room is unloaded so that the next tests start in an empty scene.
        [UnityTearDown]
        public IEnumerator UnloadRoom()
        {
            Scene room = SceneManager.GetSceneByPath(ScenePath);
            Scene empty = SceneManager.CreateScene("Empty");
            SceneManager.SetActiveScene(empty);

            if (room.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(room);
            }
        }

        // Rooms

        private IEnumerator LoadRoom()
        {
            AsyncOperation loading = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!loading.isDone)
            {
                yield return null;
            }

            player = GameObject.Find("Player");
            body = player.GetComponent<Rigidbody>();
            motor = player.GetComponent<CharacterMotor>();
            personalityBody = player.GetComponent<PersonalityBody>();
            abilities = player.GetComponent<CharacterAbilities>();
            personalities = new[] { Load("Perfectionist"), Load("Child"), Load("Protector") };
            perfectionist = personalities[0];
            child = personalities[1];
            protector = personalities[2];

            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return Steps(10);
            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(-10f, body.position.x, 0.2f, "The character must start at the start position.");
        }

        private IEnumerator WalkToTheTunnel()
        {
            Assert.IsTrue(personalityBody.TrySwitchTo(child));

            // Over the low wall, the slope, the plateau and the pit.
            yield return Walk(30f, new RunJump(-8.9f, 25), new RunJump(5.3f, 40));
            Assert.IsTrue(motor.IsGrounded);
            Assert.Greater(body.position.x, 29f);
        }

        private IEnumerator CrossTheTunnel()
        {
            yield return Walk(42f);
            Assert.Greater(body.position.x, 41f, "Child must go through the tunnel.");
        }

        private IEnumerator WalkUnderTheWell()
        {
            yield return Walk(62f);
            Assert.Greater(body.position.x, 61f);
        }

        private IEnumerator ClimbTheWell()
        {
            // Stand next to the left wall, jump along it and then jump from wall to wall.
            yield return Walk(48f);
            yield return PositionAt(50.4f);
            Assert.AreEqual(50.4f, body.position.x, 0.06f, "The character must stand next to the left wall.");

            float top = 9f;
            float direction = 0f;
            bool down = false;
            int held = 0;

            for (int step = 0; step < 900; step++)
            {
                float feet = FeetHeight();
                if (feet > top + 0.2f && body.position.x > 53f)
                {
                    break;
                }

                int contact = abilities.WallJump.ContactSide;
                if (!down && (step == 0 || contact != 0))
                {
                    down = true;
                    held = 0;
                    if (contact != 0)
                    {
                        direction = -contact;
                    }
                }
                else if (down)
                {
                    held++;
                    if (held >= 3 && motor.Velocity.y <= 0f)
                    {
                        down = false;
                    }
                }

                Stick(feet > top + 0.2f ? 1f : direction);
                Button(down);
                yield return Steps(1);
            }

            Button(false);
            Stick(1f);
            yield return StepsUntil(() => motor.IsGrounded && FeetHeight() > top - 0.3f && body.position.x > 54f, 200);
            Stick(0f);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(top, FeetHeight(), 0.3f, "Child must stand on the top of the well.");

            // Down again: over the end of the top platform and the double jump platform.
            yield return Walk(70f);
            Assert.AreEqual(0f, FeetHeight(), 0.3f);
        }

        private IEnumerator BreakTheBarrier()
        {
            Assert.IsTrue(personalityBody.TrySwitchTo(protector));
            var barrier = GameObject.Find("Breakable Barrier").GetComponent<BreakableBarrier>();

            yield return Walk(74.5f);
            Stick(0f);
            yield return Steps(20);

            Stick(1f);
            yield return PressDash();
            yield return StepsUntil(() => barrier.IsBroken, 40);

            Assert.IsTrue(barrier.IsBroken, "The dash must break the barrier.");
            yield return Steps(30);
            Stick(0f);
        }

        private IEnumerator CrossTheFirstGap()
        {
            float edge = GameObject.Find("Floor C").GetComponent<Collider>().bounds.max.x;
            float farEdge = GameObject.Find("Dash Middle Platform").GetComponent<Collider>().bounds.min.x;
            yield return CrossWith(edge, farEdge, new GroundPlan(1, 6, 1, 28, 29, -1, 1, -1));
        }

        private IEnumerator CrossTheSecondGap()
        {
            float edge = GameObject.Find("Dash Middle Platform").GetComponent<Collider>().bounds.max.x;
            float farEdge = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.min.x;
            yield return CrossWith(edge, farEdge, new GroundPlan(1, 2, 1, 11, 23, 34, 1, 41));
        }

        // Rides the horizontal platform to the island and the vertical platform up to the ledge.
        private IEnumerator RideTheMovingPlatforms()
        {
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            var horizontal = GameObject.Find("Horizontal Platform").GetComponent<MovingPlatform>();
            var vertical = GameObject.Find("Vertical Platform").GetComponent<MovingPlatform>();
            Collider horizontalBox = horizontal.GetComponent<Collider>();
            Collider verticalBox = vertical.GetComponent<Collider>();
            float endEdge = GameObject.Find("Dash End Platform").GetComponent<Collider>().bounds.max.x;
            Bounds island = GameObject.Find("Moving Zone Island").GetComponent<Collider>().bounds;
            Bounds ledge = GameObject.Find("Moving Zone Ledge").GetComponent<Collider>().bounds;

            // Onto the horizontal platform while it waits near the end platform.
            yield return PositionAt(endEdge - 1f);
            yield return StepsUntil(() => horizontalBox.bounds.min.x < endEdge + 1.2f, 1500);
            Stick(1f);
            yield return StepsUntil(() => motor.Platform == horizontal, 120);
            Stick(0f);
            Assert.AreSame(horizontal, motor.Platform, "The character must board the horizontal platform.");

            // It is carried to the island and steps off when the platform is next to it.
            yield return StepsUntil(() => horizontalBox.bounds.max.x > island.min.x - 1f, 1500);
            Assert.AreSame(horizontal, motor.Platform, "The character must stay on the platform during the ride.");
            Stick(1f);
            yield return StepsUntil(() => motor.Platform == null && motor.IsGrounded && body.position.x > island.min.x + 1f, 200);
            Stick(0f);
            Assert.IsNull(motor.Platform);
            Assert.Greater(body.position.x, island.min.x, "The character must stand on the island.");

            // Onto the vertical platform while it waits at the bottom.
            yield return PositionAt(island.max.x - 1f);
            yield return StepsUntil(() => verticalBox.bounds.max.y > 1f, 1500);
            yield return StepsUntil(() => verticalBox.bounds.max.y < 0.05f, 1500);
            Stick(1f);
            yield return StepsUntil(() => motor.Platform == vertical, 120);
            Stick(0f);
            Assert.AreSame(vertical, motor.Platform, "The character must board the vertical platform.");

            // It rises with the platform and steps onto the ledge at the top.
            yield return StepsUntil(() => verticalBox.bounds.max.y > ledge.max.y - 0.05f, 1500);
            Assert.AreSame(vertical, motor.Platform, "The character must stay on the platform during the ride.");
            Stick(1f);
            yield return StepsUntil(() => motor.Platform == null && motor.IsGrounded && body.position.x > ledge.min.x + 1f, 200);
            Stick(0f);
            Assert.Greater(body.position.x, ledge.min.x, "The character must stand on the ledge.");
        }

        // Stabilizes and crosses the single unstable platform, then the three in a row with a double jump to the last one.
        private IEnumerator CrossTheUnstablePlatforms()
        {
            UnstablePlatform single = GameObject.Find("Unstable Single").GetComponent<UnstablePlatform>();
            UnstablePlatform first = GameObject.Find("Unstable First").GetComponent<UnstablePlatform>();
            UnstablePlatform second = GameObject.Find("Unstable Second").GetComponent<UnstablePlatform>();
            UnstablePlatform third = GameObject.Find("Unstable Third").GetComponent<UnstablePlatform>();

            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            yield return PositionAt(189.5f);
            yield return UseAbility();
            yield return StepsUntil(() => single.State == StabilityState.Stable, 200);
            Assert.AreEqual(StabilityState.Stable, single.State);

            yield return Walk(205f, new RunJump(190.3f, 25), new RunJump(196.3f, 25));
            Assert.IsTrue(motor.IsGrounded);
            Assert.Greater(body.position.x, 199f, "The character must stand on the island.");

            // From the start of the row only the first two platforms are in reach.
            yield return PositionAt(208.6f);
            yield return UseAbility();
            Assert.AreNotEqual(StabilityState.Unstable, first.State);
            Assert.AreNotEqual(StabilityState.Unstable, second.State);
            Assert.AreEqual(StabilityState.Unstable, third.State, "The third platform is out of reach.");
            yield return StepsUntil(() => first.State == StabilityState.Stable && second.State == StabilityState.Stable, 200);

            yield return Walk(215.1f, new RunJump(209.1f, 12), new RunJump(212.9f, 12));
            Assert.AreEqual(6f, FeetHeight(), 0.3f, "The character must stand on the second platform.");
            yield return PositionAt(215.1f);
            yield return StepsUntil(() => abilities.Stabilize.CooldownLeft <= 0f, 100);
            yield return UseAbility();
            Assert.AreNotEqual(StabilityState.Unstable, third.State, "From the second platform the third is in reach.");

            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            yield return StepsUntil(() => third.State == StabilityState.Stable, 200);
            yield return DoubleJumpOnto(216.2f, 218.9f);
            Assert.AreEqual(10f, FeetHeight(), 0.3f, "Child must land on the third platform.");

            yield return Walk(226f, new RunJump(219.9f, 14));
        }

        private IEnumerator UseAbility()
        {
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return Steps(1);
        }

        // Jumps straight up from a position until the top of the jump, jumps again in the air
        // and then moves over the platform above.
        private IEnumerator DoubleJumpOnto(float jumpX, float landingX)
        {
            yield return PositionAt(jumpX);

            Button(true);
            yield return Steps(19);
            Button(false);
            yield return Steps(2);
            Button(true);
            yield return Steps(6);
            Stick(1f);
            yield return StepsUntil(() => body.position.x >= landingX, 100);
            Button(false);
            Stick(0f);
            yield return StepsUntil(() => motor.IsGrounded, 200);
            yield return Steps(10);
        }

        // Walking, input and plans

        private struct RunJump
        {
            public float X;
            public int HoldSteps;

            public RunJump(float x, int holdSteps)
            {
                X = x;
                HoldSteps = holdSteps;
            }
        }

        // Walks to a position. A jump starts when the character reaches its position and the button is held for its steps.
        private IEnumerator Walk(float targetX, params RunJump[] jumps)
        {
            int next = 0;
            int holdLeft = 0;
            for (int step = 0; step < 3000 && body.position.x < targetX; step++)
            {
                Stick(1f);

                if (next < jumps.Length && body.position.x >= jumps[next].X)
                {
                    holdLeft = jumps[next].HoldSteps;
                    next++;
                }

                Button(holdLeft > 0);
                holdLeft = Mathf.Max(holdLeft - 1, 0);
                yield return Steps(1);
            }

            Button(false);
            Stick(0f);
        }

        // Moves slowly to a position and stops there.
        private IEnumerator PositionAt(float x)
        {
            Button(false);
            AbilityButton(false);
            for (int step = 0; step < 1500; step++)
            {
                float distance = x - body.position.x;
                if (Mathf.Abs(distance) < 0.04f && Mathf.Abs(motor.Velocity.x) < 0.3f)
                {
                    break;
                }

                // The stick has a dead zone, so slow movement needs a value clearly above it.
                float stick = Mathf.Sign(distance) * Mathf.Clamp(Mathf.Abs(distance) * 0.6f + 0.15f, 0.2f, 1f);
                Stick(stick);
                yield return Steps(1);
            }

            Stick(0f);
            yield return Steps(25);
        }

        private struct GroundPlan
        {
            public int Jumper, DashBefore, SwitchBefore, ToProtector, SecondDash, SwitchBack, Target, DoubleJump;

            public GroundPlan(int jumper, int dashBefore, int switchBefore, int toProtector, int secondDash, int switchBack, int target, int doubleJump)
            {
                Jumper = jumper;
                DashBefore = dashBefore;
                SwitchBefore = switchBefore;
                ToProtector = toProtector;
                SecondDash = secondDash;
                SwitchBack = switchBack;
                Target = target;
                DoubleJump = doubleJump;
            }
        }

        // Finds where the run of the plan takes off when it starts at rest, then starts the run so that the jump is at the edge.
        private IEnumerator CrossWith(float edge, float farEdge, GroundPlan plan)
        {
            float offset = 0f;
            yield return Switch(protector);
            yield return PositionAt(edge - 15f);
            float start = body.position.x;
            yield return RunPlan(plan, true, 0f, value => offset = value - start);

            Assert.IsTrue(personalityBody.TrySwitchTo(protector));
            yield return PositionAt(edge - offset);
            bool crossed = false;
            yield return RunPlan(plan, false, farEdge, value => crossed = value > 0f);

            Assert.IsTrue(crossed, "The plan must land on the far platform.");
        }

        private IEnumerator Switch(PersonalityDefinition personality)
        {
            personalityBody.TrySwitchTo(personality);
            yield return Steps(1);
        }

        // Runs the plan. A dry run stops at the jump and reports where it is. A real run reports 1 when it lands beyond the far edge.
        private IEnumerator RunPlan(GroundPlan plan, bool dry, float farEdge, System.Action<float> report)
        {
            Stick(1f);
            for (int step = -60; step <= 200; step++)
            {
                if (plan.DashBefore > 0 && step == -plan.DashBefore) AbilityButton(true);
                else if (plan.DashBefore > 0 && step == -plan.DashBefore + 1) AbilityButton(false);
                if (plan.Jumper != 2 && step == -plan.SwitchBefore) personalityBody.TrySwitchTo(personalities[plan.Jumper]);

                if (step == 0)
                {
                    if (dry)
                    {
                        report(body.position.x);
                        Stick(0f);
                        Button(false);
                        yield break;
                    }

                    Button(true);
                }

                if (plan.ToProtector != -1 && step == plan.ToProtector) personalityBody.TrySwitchTo(protector);
                if (plan.SecondDash != -1 && step == plan.SecondDash) AbilityButton(true);
                else if (plan.SecondDash != -1 && step == plan.SecondDash + 1) AbilityButton(false);
                if (plan.SwitchBack != -1 && step == plan.SwitchBack) personalityBody.TrySwitchTo(personalities[plan.Target]);
                if (plan.DoubleJump != -1 && step == plan.DoubleJump - 1) Button(false);
                if (plan.DoubleJump != -1 && step == plan.DoubleJump) Button(true);

                yield return Steps(1);

                if (!dry && step > 1 && motor.IsGrounded && body.position.x > farEdge)
                {
                    report(1f);
                    Stick(0f);
                    Button(false);
                    yield break;
                }

                if (body.position.y < -3f)
                {
                    break;
                }
            }

            report(0f);
        }

        private IEnumerator PressDash()
        {
            AbilityButton(false);
            yield return Steps(1);
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
        }

        private IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames; frame++)
            {
                yield return new WaitForFixedUpdate();

                if (condition())
                {
                    yield break;
                }
            }
        }

        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }
    }
}
