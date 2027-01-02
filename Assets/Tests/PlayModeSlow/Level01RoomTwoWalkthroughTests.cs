using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Plays the second room of Level01, the tunnel, with the Perfectionist and the Child.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class Level01RoomTwoWalkthroughTests : Level01WalkthroughFixture
    {
        private const float GroundHeight = 2.7f;
        private const float StepHeight = GroundHeight + 3.7f;
        private const float BridgeLevel = StepHeight + 5.5f;
        private const float TopLevel = BridgeLevel + 5.5f;

        [UnityTest, Timeout(900000)]
        public IEnumerator TheTwoRoomsCanBePlayedFromTheStartToTheUnlockOfTheProtector()
        {
            yield return LoadLevel();
            yield return PlayFirstRoom();
            Assert.IsTrue(roster.IsUnlocked(Load("Child")), "The Child is unlocked at the end of the first room.");

            int roomStart = stepsPlayed;
            yield return Walk(132f);
            yield return SwitchTo(GamepadButton.RightShoulder, "Child");

            yield return Walk(149f);
            Assert.AreEqual(GroundHeight, FeetHeight(), 0.2f, "The Child walks inside the tunnel.");

            yield return Walk(166f, new RunJump(153.5f, DoubleJump));
            Assert.AreEqual(StepHeight, FeetHeight(), 0.2f, "The Child is on the high step.");

            yield return Walk(181f, new RunJump(167.6f, DoubleJump));
            Assert.AreEqual(StepHeight, FeetHeight(), 0.2f, "The Child crossed the gap of seven.");

            yield return Walk(186.3f);
            yield return ClimbWell(190f);
            Assert.AreEqual(BridgeLevel, FeetHeight(), 0.2f, "The Child is out of the well.");

            yield return Walk(198f);
            yield return SwitchTo(GamepadButton.LeftShoulder, "Perfectionist");
            yield return StabilizeAndCross("Bridge Short", 219f, 201f);
            Assert.AreEqual(BridgeLevel, FeetHeight(), 0.2f, "The Perfectionist crossed the short bridge.");

            yield return SwitchTo(GamepadButton.RightShoulder, "Child");
            yield return Walk(238f, new RunJump(225.6f, DoubleJump));
            Assert.AreEqual(BridgeLevel, FeetHeight(), 0.2f, "The Child crossed the second gap.");

            yield return Walk(246.8f);
            Assert.AreEqual(BridgeLevel, FeetHeight(), 0.2f, "The Child walked through the tunnel to its end.");

            yield return ClimbWell(250f);
            Assert.AreEqual(TopLevel, FeetHeight(), 0.2f, "The Child is out of the well with the void.");

            yield return Walk(257f);
            Assert.IsTrue(roster.IsUnlocked(Load("Protector")), "The end of the room unlocks the Protector.");
            Assert.AreEqual(0, respawnCount, "The whole route is played without a fall.");
            Assert.LessOrEqual((stepsPlayed - roomStart) * PhysicsStep, 60f, "The second room is played in about a minute.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ThePerfectionistCannotEnterTheTunnel()
        {
            yield return LoadLevel();
            yield return PlaceOnGround(140f, GroundHeight);

            yield return Walk(160f);

            Assert.AreEqual("Perfectionist", personalityBody.Current.personalityName);
            Assert.Less(body.position.x, 146f, "The tunnel is too low for the Perfectionist.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ASwitchRefusedInTheTunnelMakesTheCharacterShake()
        {
            yield return LoadLevel();
            roster.Unlock(Load("Child"));
            yield return PlaceOnGround(132f, GroundHeight);
            yield return SwitchTo(GamepadButton.RightShoulder, "Child");

            yield return Walk(149f);
            var reaction = player.GetComponent<SwitchRefusedReaction>();
            Transform capsule = player.transform.Find("Visual");
            Assert.IsFalse(reaction.IsReacting);

            yield return PressShoulder(GamepadButton.LeftShoulder);
            Assert.AreEqual("Child", personalityBody.Current.personalityName, "There is no room for the Perfectionist.");
            Assert.IsTrue(reaction.IsReacting, "The character shows that the switch was refused.");

            float widest = 0f;
            for (int frame = 0; frame < 30; frame++)
            {
                widest = Mathf.Max(widest, Mathf.Abs(capsule.localPosition.x));
                yield return null;
            }

            Assert.Greater(widest, 0.02f, "The capsule moves while it reacts.");

            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(reaction.IsReacting);
            Assert.AreEqual(0f, capsule.localPosition.x, 0.0001f, "The capsule is back in place.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheDoubleJumpHintShowsBeforeTheStepAndNeedsTwoPresses()
        {
            yield return LoadLevel();
            roster.Unlock(Load("Child"));
            yield return PlaceOnGround(132f, GroundHeight);
            yield return SwitchTo(GamepadButton.RightShoulder, "Child");
            yield return PlaceOnGround(155f, GroundHeight);

            ControlHintZone hint = GameObject.Find("Hint Double Jump").GetComponent<ControlHintZone>();
            yield return Steps(5);
            Assert.IsTrue(hint.IsShowing, "The hint shows before the step.");
            StringAssert.EndsWith("x2", hint.Label.text);

            yield return PlayPattern("####################...", 0f);
            Assert.IsTrue(hint.IsShowing, "One jump does not end the hint.");

            yield return PlayPattern("####", 0f);
            yield return Steps(2);
            Assert.IsFalse(hint.IsShowing);
            Assert.IsTrue(hint.IsDone, "The second press in the air ends the hint.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheChildAloneCannotCrossTheShortBridge()
        {
            yield return LoadLevel();
            roster.Unlock(Load("Child"));
            yield return PlaceOnGround(132f, GroundHeight);
            yield return SwitchTo(GamepadButton.RightShoulder, "Child");

            float farthest = 0f;
            float[] startsAt = { 198f, 200.5f, 202.5f, 204.5f };
            string[] jumps =
            {
                DoubleJump,
                "####################.......################",
                "##########..........################",
                "##########################...################"
            };

            foreach (float start in startsAt)
            {
                foreach (string jump in jumps)
                {
                    yield return PlaceOnGround(start - 2f, BridgeLevel);
                    yield return Steps(6);

                    int index = -1;
                    for (int step = 0; step < 220 && body.position.y > BridgeLevel - 6f; step++)
                    {
                        if (index < 0 && body.position.x >= start)
                        {
                            index = 0;
                        }

                        Stick(1f);
                        Button(index >= 0 && index < jump.Length && jump[index] == '#');
                        index = index < 0 ? index : index + 1;
                        yield return Steps(1);
                        stepsPlayed++;
                        farthest = Mathf.Max(farthest, body.position.x);
                    }
                }
            }

            Button(false);
            Stick(0f);
            Assert.Less(farthest, 213f, "The Child never got to the other side of the bridge.");
        }
    }
}
