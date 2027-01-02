using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Plays the first room of Level01 with the only personality the player has there.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class Level01RoomOneWalkthroughTests : Level01WalkthroughFixture
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator ThePlayerStartsAsThePerfectionistAloneAndSwitchingDoesNothing()
        {
            yield return LoadLevel();

            Assert.AreEqual("Perfectionist", personalityBody.Current.personalityName);
            Assert.AreEqual(1, roster.Unlocked.Count);

            yield return PressShoulder(GamepadButton.RightShoulder);
            yield return PressShoulder(GamepadButton.LeftShoulder);

            Assert.AreEqual("Perfectionist", personalityBody.Current.personalityName);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheFirstHintShowsTheMoveKeysAtTheStart()
        {
            yield return LoadLevel();

            ControlHintZone hint = GameObject.Find("Hint Move").GetComponent<ControlHintZone>();
            Assert.IsTrue(hint.IsShowing);
            Assert.IsNotEmpty(hint.Label.text);
            Assert.IsFalse(hint.Label.text.Contains("|"), "The hint shows one key, not the list of every binding.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheRoomCanBePlayedFromTheStartToTheEndAndUnlocksTheChild()
        {
            yield return LoadLevel();

            yield return PlayFirstRoom();

            Assert.IsTrue(roster.IsUnlocked(Load("Child")), "The Child is unlocked at the end of the room.");
            Assert.AreEqual(2.7f, FeetHeight(), 0.2f, "The character stands on the last plateau.");
            Assert.LessOrEqual(stepsPlayed * PhysicsStep, 60f, "The room is short.");

            ControlHintZone hint = GameObject.Find("Hint Switch").GetComponent<ControlHintZone>();
            yield return Steps(5);
            Assert.IsTrue(hint.IsShowing, "The hint of the switch key shows after the unlock.");

            yield return PressShoulder(GamepadButton.RightShoulder);
            Assert.AreEqual("Child", personalityBody.Current.personalityName);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FallingIntoTheVoidBringsTheCharacterBackToTheLastRespawn()
        {
            yield return LoadLevel();

            yield return Walk(44f, new RunJump(20.8f, FullJumpSteps), new RunJump(33.2f, FullJumpSteps));
            yield return Walk(48f);
            yield return StepsUntil(() => body.position.x < 44f && motor.IsGrounded, 400);

            Assert.Less(body.position.x, 44f, "The character is back before the void.");
            Assert.AreEqual(41f, body.position.x, 0.6f);
            Assert.IsTrue(roster.IsUnlocked(Load("Perfectionist")));
        }
    }
}
