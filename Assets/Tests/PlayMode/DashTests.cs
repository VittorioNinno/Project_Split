using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the dash of Protector and for the barriers it breaks.
    public class DashTests : PersonalityTestFixture
    {
        private const float WallFace = 1.5f;

        private DashAbility dash;
        private CharacterAbilities abilities;
        private Keyboard dashKeyboard;

        [SetUp]
        public void CreateDash()
        {
            dash = MakeDash(18f, 0.2f, 0.5f, 40f, 12f);
            protector.abilities = new AbilityDefinition[] { dash };

            var doubleJump = ScriptableObject.CreateInstance<DoubleJumpAbility>();
            doubleJump.jumpHeight = 2f;
            createdAssets.Add(doubleJump);

            var wallJump = ScriptableObject.CreateInstance<WallJumpAbility>();
            wallJump.pushSpeed = 6f;
            wallJump.jumpHeight = 2f;
            wallJump.controlLockTime = 0.3f;
            wallJump.coyoteTime = 0.1f;
            wallJump.slideSpeed = 2f;
            wallJump.maxWallAngle = 15f;
            wallJump.checkDistance = 0.05f;
            createdAssets.Add(wallJump);

            child.abilities = new AbilityDefinition[] { doubleJump, wallJump };
        }

        [TearDown]
        public void RemoveDashKeyboard()
        {
            if (dashKeyboard != null && dashKeyboard.added)
            {
                InputSystem.RemoveDevice(dashKeyboard);
            }
        }

        // Input

        [UnityTest]
        public IEnumerator TheWestButtonOfTheAssignedGamepadStartsADash()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            yield return PressDash();

            Assert.IsTrue(abilities.IsDashing);
        }

        [UnityTest]
        public IEnumerator ADashButtonOnAnotherGamepadIsIgnored()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            playerInput.AssignDevices(pad);
            Gamepad other = AddExtraPad();
            InputSystem.QueueStateEvent(other, new UnityEngine.InputSystem.LowLevel.GamepadState { buttons = 1u << (int)GamepadButton.West });
            yield return Steps(3);

            Assert.IsFalse(abilities.IsDashing);
        }

        [UnityTest]
        public IEnumerator LeftShiftOnTheAssignedKeyboardStartsADash()
        {
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior previousBackground = settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            try
            {
                Floor();
                CreateProtector(0f);
                dashKeyboard = InputSystem.AddDevice<Keyboard>();
                playerInput.AssignDevices(dashKeyboard);
                yield return SettleAndResetCounters();

                InputSystem.QueueStateEvent(dashKeyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.LeftShift));
                yield return Steps(2);

                Assert.IsTrue(abilities.IsDashing);
            }
            finally
            {
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
            }
        }

        // Direction, gravity and configuration

        [UnityTest]
        public IEnumerator TheDashGoesInTheDirectionThatIsPressed()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Stick(-1f);
            yield return PressDash();

            Assert.AreEqual(-dash.speed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator WithNoDirectionTheDashGoesWhereTheCharacterFaces()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Stick(-1f);
            yield return Steps(5);
            Stick(0f);
            yield return Steps(15);
            yield return PressDash();

            Assert.AreEqual(-dash.speed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator AtTheStartTheDashGoesToTheRight()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            yield return PressDash();

            Assert.AreEqual(dash.speed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheDashIsHorizontalAndSuspendsGravity()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 6f);
            yield return Steps(1);
            float height = FeetHeight();
            yield return PressDash();

            for (int step = 0; step < 6; step++)
            {
                Assert.IsTrue(abilities.IsDashing);
                Assert.AreEqual(0f, motor.Velocity.y, 1e-4f);
                Assert.AreEqual(height, FeetHeight(), 0.05f);
                yield return Steps(1);
            }

            yield return Steps(8);
            Assert.Less(motor.Velocity.y, 0f, "Gravity must come back after the dash.");
        }

        [UnityTest]
        public IEnumerator SpeedAndDurationSetTheDistance()
        {
            dash.speed = 12f;
            dash.duration = 0.3f;

            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            float start = body.position.x;
            yield return PressDash();
            yield return StepsUntil(() => !abilities.IsDashing, 40);

            Assert.AreEqual(dash.Distance, body.position.x - start, 0.4f);
        }

        [UnityTest]
        public IEnumerator TheCooldownBlocksTheNextDashUntilItEnds()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            yield return PressDash();
            yield return StepsUntil(() => !abilities.IsDashing, 40);

            yield return PressDash();
            Assert.IsFalse(abilities.IsDashing, "The cooldown must still block the dash.");

            yield return Steps(Mathf.CeilToInt(dash.cooldown / PhysicsStep));
            yield return PressDash();
            Assert.IsTrue(abilities.IsDashing, "The dash must work after the cooldown.");
        }

        // One dash per flight

        [UnityTest]
        public IEnumerator OnlyOneDashIsAllowedPerFlight()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 40f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(abilities.IsDashing);
            yield return StepsUntil(() => !abilities.IsDashing, 40);
            yield return Steps(Mathf.CeilToInt(dash.cooldown / PhysicsStep));

            yield return PressDash();
            Assert.IsFalse(abilities.IsDashing, "A second dash in the same flight must not work.");
        }

        [UnityTest]
        public IEnumerator ADashFromTheGroundDoesNotUseTheDashOfTheFlight()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            yield return PressDash();
            yield return StepsUntil(() => !abilities.IsDashing, 40);
            Assert.IsFalse(abilities.Dash.IsSpent);

            yield return Steps(Mathf.CeilToInt(dash.cooldown / PhysicsStep));
            Place(body.position.x, 8f);
            yield return Steps(1);
            yield return PressDash();

            Assert.IsTrue(abilities.IsDashing);
        }

        [UnityTest]
        public IEnumerator LandingRestoresTheDashInTheSameStep()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 3f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(abilities.Dash.IsSpent);

            AbilityButton(false);
            yield return StepsUntil(() => motor.IsGrounded, 200);

            Assert.IsTrue(motor.IsGrounded);
            Assert.IsFalse(abilities.Dash.IsSpent);
        }

        [UnityTest]
        public IEnumerator ChangingPersonalityDoesNotRestoreTheDash()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 40f);
            yield return Steps(1);
            yield return PressDash();
            yield return StepsUntil(() => !abilities.IsDashing, 40);
            yield return Steps(Mathf.CeilToInt(dash.cooldown / PhysicsStep));
            Assert.IsFalse(motor.IsGrounded);

            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Assert.IsTrue(personalityBody.TrySwitchTo(protector));
            yield return PressDash();

            Assert.IsFalse(abilities.IsDashing);
        }

        // Changing personality and jumping

        [UnityTest]
        public IEnumerator ChangingPersonalityEndsTheDashButKeepsTheSpeed()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 8f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(abilities.IsDashing);

            Assert.IsTrue(personalityBody.TrySwitchTo(child));

            Assert.IsFalse(abilities.IsDashing);
            Assert.AreEqual(dash.speed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheExtraSpeedFadesInTheAirAtTheConfiguredRate()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 12f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Stick(1f);

            float start = motor.Velocity.x;
            yield return Steps(10);

            Assert.AreEqual(start - dash.exitDecelerationInAir * 10 * PhysicsStep, motor.Velocity.x, 0.1f);

            yield return Steps(40);
            Assert.AreEqual(child.movementParams.maxRunSpeed, motor.Velocity.x, 0.1f, "It must end at the normal top speed.");
        }

        [UnityTest]
        public IEnumerator TheExtraSpeedFadesOnTheGroundAtTheConfiguredRate()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));

            float start = motor.Velocity.x;
            yield return Steps(5);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(start - dash.exitDecelerationOnGround * 5 * PhysicsStep, motor.Velocity.x, 0.15f);
        }

        [UnityTest]
        public IEnumerator WithNoInputTheExtraSpeedStillFadesGradually()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 12f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Stick(0f);

            float start = motor.Velocity.x;
            yield return Steps(10);

            Assert.AreEqual(start - dash.exitDecelerationInAir * 10 * PhysicsStep, motor.Velocity.x, 0.1f);
        }

        [UnityTest]
        public IEnumerator PressingTheOppositeDirectionEndsTheFadeAtOnce()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 12f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            yield return Steps(2);

            float before = motor.Velocity.x;
            Stick(-1f);
            yield return Steps(5);

            Assert.IsFalse(abilities.Dash.IsDecaying);
            float fadeOnly = before - dash.exitDecelerationInAir * 5 * PhysicsStep;
            Assert.Less(motor.Velocity.x, fadeOnly - 2f, "The normal control must take over.");
        }

        [UnityTest]
        public IEnumerator ACharacterCanJumpDuringTheDash()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return PressDash();
            Assert.IsTrue(abilities.IsDashing);

            Button(true);
            yield return Steps(2);

            Assert.IsFalse(abilities.IsDashing);
            Assert.Greater(motor.Velocity.y, 0f);
            Assert.Greater(motor.Velocity.x, protector.movementParams.maxRunSpeed + 1f, "The speed must be kept.");
        }

        [UnityTest]
        public IEnumerator ACharacterCanJumpRightAfterTheSwitch()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 12f);
            yield return Steps(1);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));

            float speed = motor.Velocity.x;
            yield return PressJump();

            Assert.Greater(motor.Velocity.y, 0f, "The double jump of Child must work right away.");
            Assert.AreEqual(speed, motor.Velocity.x, 1f);
        }

        [UnityTest]
        public IEnumerator AWallJumpDuringTheFadeInterruptsItAndAppliesItsOwnPush()
        {
            Floor();
            Box(new Vector3(-WallFace - 0.5f, 30f, 0f), new Vector3(1f, 60f, 8f));
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(-WallFace + protector.capsuleRadius + 0.5f, 12f);
            yield return Steps(1);
            Stick(1f);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Assert.IsTrue(abilities.Dash.IsDecaying);

            Stick(0f);
            motor.Reposition(new Vector3(-WallFace + child.capsuleRadius + 0.03f, body.position.y, 0f));
            yield return PressJumpUntil(() => abilities.WallJump.LastJumpSide != 0);

            var wallJump = (WallJumpAbility)child.abilities[1];
            Assert.IsFalse(abilities.Dash.IsDecaying);
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);

            yield return Steps(4);
            Assert.AreEqual(wallJump.pushSpeed, motor.Velocity.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator AGroundJumpAfterTheDashKeepsAllTheSpeedAndFadesAtTheAirRate([Values(60f, 30f, 15f, 50f)] float framesPerSecond)
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();
            SetFramesPerSecond(framesPerSecond);

            Stick(1f);
            yield return PressDashUntil(() => abilities.IsDashing);
            yield return StepsUntil(() => !abilities.IsDashing, 60);
            Assert.IsTrue(abilities.Dash.IsDecaying);
            Assert.IsTrue(motor.IsGrounded);

            Assert.Greater(motor.Velocity.x, dash.speed - 3f);
            float before = motor.Velocity.x;
            float fixedStep = Time.fixedDeltaTime;

            Button(false);
            yield return Steps(1);
            Button(true);

            float lastGrounded = motor.Velocity.x;
            for (int frame = 0; frame < 8 && motor.IsGrounded; frame++)
            {
                lastGrounded = motor.Velocity.x;
                yield return Steps(1);
            }

            Assert.IsFalse(motor.IsGrounded);
            float afterTakeoff = motor.Velocity.x;
            Assert.GreaterOrEqual(afterTakeoff, lastGrounded - dash.exitDecelerationInAir * fixedStep - 0.01f, "The takeoff step must not lose speed at the ground rate.");

            yield return Steps(5);
            float expected = afterTakeoff - dash.exitDecelerationInAir * fixedStep * 5;
            Assert.AreEqual(expected, motor.Velocity.x, dash.exitDecelerationInAir * fixedStep * 3 + 0.05f);
            Assert.Greater(motor.Velocity.x, afterTakeoff - dash.exitDecelerationOnGround * fixedStep * 5, "The air rate is lower than the ground rate.");
        }

        [UnityTest]
        public IEnumerator ADoubleJumpAfterTheDashKeepsTheSpeedAndFadesAtTheAirRate()
        {
            Floor();
            CreateProtector(0f);
            yield return SettleAndResetCounters();

            Place(0f, 12f);
            yield return Steps(1);
            Stick(1f);
            yield return PressDash();
            Assert.IsTrue(personalityBody.TrySwitchTo(child));
            Assert.IsTrue(abilities.Dash.IsDecaying);

            float before = motor.Velocity.x;
            yield return PressJumpUntil(() => motor.Velocity.y > 0f);
            Assert.AreEqual(before, motor.Velocity.x, dash.exitDecelerationInAir * 3 * PhysicsStep + 0.01f);
            Assert.IsTrue(abilities.Dash.IsDecaying, "The speed must keep fading after the double jump.");

            float start = motor.Velocity.x;
            yield return Steps(10);
            Assert.AreEqual(start - dash.exitDecelerationInAir * 10 * PhysicsStep, motor.Velocity.x, 0.1f);
        }

        // Slopes

        [UnityTest]
        public IEnumerator ADashFollowsAWalkableSlopeUphill()
        {
            dash.duration = 0.4f;
            Floor();
            SlopeWithPlateau(5f, 10f, 20f);
            CreateProtector(2.5f);
            yield return SettleAndResetCounters();

            float start = body.position.x;
            yield return PressDash();

            int steps = 0;
            while (abilities.IsDashing && steps < 60)
            {
                Assert.IsTrue(motor.IsGrounded, "The character left the ground at step " + steps);
                yield return Steps(1);
                steps++;
            }

            float expected = dash.speed * PhysicsStep * steps * Mathf.Cos(20f * Mathf.Deg2Rad) * 0.5f;
            Assert.Greater(body.position.x - start, expected + 2f, "The dash must go on along the slope.");
            Assert.Greater(FeetHeight(), 1f, "The character should be on the slope.");
        }

        [UnityTest]
        public IEnumerator ADashFollowsAWalkableSlopeDownhill()
        {
            dash.duration = 0.4f;
            Floor();
            float rise = SlopeWithPlateau(5f, 10f, 20f);
            CreateProtector(17f);
            yield return SettleAndResetCounters();
            Place(17f, rise);
            yield return StepsUntil(() => motor.IsGrounded, 60);
            Assert.IsTrue(motor.IsGrounded);

            float start = body.position.x;
            Stick(-1f);
            yield return PressDash();

            int steps = 0;
            while (abilities.IsDashing && steps < 60)
            {
                Assert.IsTrue(motor.IsGrounded, "The character left the ground at step " + steps);
                yield return Steps(1);
                steps++;
            }

            Assert.Less(body.position.x, start - 4f);
            Assert.Less(FeetHeight(), rise - 1f, "The character should have gone down the slope.");
        }

        // Barriers

        [UnityTest]
        public IEnumerator WalkingIntoABarrierDoesNotBreakIt()
        {
            Floor();
            CreateProtector(0f);
            BreakableBarrier barrier = MakeBarrier(new Vector3(3f, 1.5f, 0f), new Vector3(0.5f, 3f, 1f));
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return Steps(60);

            Assert.IsFalse(barrier.IsBroken);
            Assert.Less(body.position.x, 3f);
        }

        [UnityTest]
        public IEnumerator ADashBreaksABarrierWithoutSlowingTheCharacter()
        {
            Floor();
            CreateProtector(0f);
            BreakableBarrier barrier = MakeBarrier(new Vector3(2.5f, 1.5f, 0f), new Vector3(0.5f, 3f, 1f));
            int broken = 0;
            barrier.Broken += () => broken++;
            yield return SettleAndResetCounters();

            yield return PressDash();
            float lowestSpeed = dash.speed;
            while (abilities.IsDashing)
            {
                lowestSpeed = Mathf.Min(lowestSpeed, Mathf.Abs(motor.Velocity.x));
                yield return Steps(1);
            }

            Assert.IsTrue(barrier.IsBroken);
            Assert.AreEqual(1, broken);
            Assert.AreEqual(dash.speed, lowestSpeed, 0.01f, "The barrier must not slow the dash.");
            Assert.Greater(body.position.x, 3.2f, "The character must go through the barrier.");
        }

        [UnityTest]
        public IEnumerator ANormalWallStopsTheDash()
        {
            Floor();
            CreateProtector(0f);
            Box(new Vector3(2.5f, 3f, 0f), new Vector3(0.5f, 6f, 8f));
            yield return SettleAndResetCounters();

            yield return PressDash();
            yield return StepsUntil(() => !abilities.IsDashing, 20);

            Assert.IsFalse(abilities.IsDashing);
            Assert.AreEqual(0f, motor.Velocity.x, 0.01f);
            Assert.Less(body.position.x + protector.capsuleRadius, 2.25f);
        }

        [UnityTest]
        public IEnumerator NothingIsCrossedAtAnyFrameRate([Values(60f, 30f, 15f)] float framesPerSecond)
        {
            Floor();
            CreateProtector(0f);
            BreakableBarrier barrier = MakeBarrier(new Vector3(2.3f, 1.5f, 0f), new Vector3(0.05f, 3f, 1f));
            Box(new Vector3(6f, 3f, 0f), new Vector3(0.05f, 6f, 8f));
            yield return SettleAndResetCounters();
            SetFramesPerSecond(framesPerSecond);

            yield return PressDashUntil(() => abilities.IsDashing);
            yield return StepsUntil(() => !abilities.IsDashing, 60);

            Assert.IsTrue(barrier.IsBroken, "The thin barrier must be broken.");
            Assert.Greater(body.position.x, 2.5f, "The character must be past the barrier.");
            Assert.Less(body.position.x + protector.capsuleRadius, 6f, "The thin wall must not be crossed.");
        }

        [UnityTest]
        public IEnumerator ABrokenBarrierComesBackWhenTheCharacterRespawns()
        {
            Floor();
            CreateProtector(0f);
            var respawn = player.AddComponent<FallRespawn>();
            BreakableBarrier barrier = MakeBarrier(new Vector3(2.5f, 1.5f, 0f), new Vector3(0.5f, 3f, 1f), respawn);
            int restored = 0;
            barrier.Restored += () => restored++;
            yield return SettleAndResetCounters();

            yield return PressDash();
            yield return StepsUntil(() => barrier.IsBroken, 20);
            Assert.IsTrue(barrier.IsBroken);

            yield return Steps(15);
            Place(30f, -20f);
            yield return Steps(5);

            Assert.IsFalse(barrier.IsBroken);
            Assert.AreEqual(1, restored);
            Assert.IsTrue(barrier.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator ABarrierWaitsWhileACharacterIsInsideItsSpace()
        {
            Floor();
            CreateProtector(0f);
            var respawn = player.AddComponent<FallRespawn>();
            BreakableBarrier barrier = MakeBarrier(new Vector3(2.5f, 1.5f, 0f), new Vector3(0.5f, 3f, 1f), respawn);
            yield return SettleAndResetCounters();

            yield return PressDash();
            yield return StepsUntil(() => barrier.IsBroken, 20);
            yield return Steps(15);

            TestCharacter other = BuildCharacter(new Vector3(2.5f, 1.05f, 0f), false);
            created.Add(other.Object);
            yield return Steps(10);

            Place(30f, -20f);
            yield return Steps(8);
            Assert.IsTrue(barrier.IsBroken, "The barrier must wait while the other character is inside.");

            other.Motor.Teleport(new Vector3(-10f, 1.05f, 0f));
            yield return Steps(5);
            Assert.IsFalse(barrier.IsBroken, "The barrier must come back once the space is free.");
        }

        [UnityTest]
        public IEnumerator AfterAFallTheCharacterAppearsAtTheLastRespawnPointItReached()
        {
            Floor();
            CreateProtector(0f);
            player.AddComponent<FallRespawn>();

            var pointObject = new GameObject("Respawn Point");
            pointObject.transform.position = new Vector3(6f, 1.5f, 0f);
            var trigger = pointObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1f, 6f, 8f);
            pointObject.AddComponent<RespawnPoint>();
            created.Add(pointObject);
            yield return SettleAndResetCounters();

            Stick(1f);
            yield return StepsUntil(() => body.position.x > 7f, 200);
            Stick(0f);
            yield return Steps(3);

            Place(30f, -20f);
            yield return Steps(3);

            Assert.AreEqual(6f, body.position.x, 0.05f);
        }

        // Helpers

        private DashAbility MakeDash(float speed, float duration, float cooldown, float onGround, float inAir)
        {
            var ability = ScriptableObject.CreateInstance<DashAbility>();
            ability.speed = speed;
            ability.duration = duration;
            ability.cooldown = cooldown;
            ability.exitDecelerationOnGround = onGround;
            ability.exitDecelerationInAir = inAir;
            createdAssets.Add(ability);
            return ability;
        }

        private void CreateProtector(float x)
        {
            CreatePersonalityPlayer(new Vector3(x, 1.4f, 0f), protector);
            abilities = player.GetComponent<CharacterAbilities>();
        }

        private BreakableBarrier MakeBarrier(Vector3 center, Vector3 size, params FallRespawn[] respawns)
        {
            var barrierObject = new GameObject("Barrier");
            barrierObject.SetActive(false);
            barrierObject.transform.position = center;
            barrierObject.AddComponent<BoxCollider>().size = size;

            var barrier = barrierObject.AddComponent<BreakableBarrier>();
            SetField(barrier, "respawns", respawns);
            created.Add(barrierObject);
            barrierObject.SetActive(true);
            return barrier;
        }

        // Puts the feet of the character at a position, in the air and without speed.
        private void Place(float x, float feetHeight)
        {
            var capsule = player.GetComponent<CapsuleCollider>();
            motor.Teleport(new Vector3(x, feetHeight + capsule.height * 0.5f + 0.03f, 0f));
        }

        private IEnumerator PressDash()
        {
            AbilityButton(false);
            yield return Steps(1);
            AbilityButton(true);
            yield return Steps(1);
            AbilityButton(false);
        }

        private IEnumerator PressDashUntil(System.Func<bool> reacted)
        {
            AbilityButton(false);
            yield return Steps(1);
            AbilityButton(true);
            yield return StepsUntil(reacted, 8);
            AbilityButton(false);
        }

        private IEnumerator PressJump()
        {
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return Steps(1);
        }

        private IEnumerator PressJumpUntil(System.Func<bool> reacted)
        {
            Button(false);
            yield return Steps(1);
            Button(true);
            yield return StepsUntil(reacted, 8);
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
    }
}
