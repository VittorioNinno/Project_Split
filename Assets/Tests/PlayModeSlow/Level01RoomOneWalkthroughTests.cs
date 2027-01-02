using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Plays the first room of Level01 with the only personality the player has there.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class Level01RoomOneWalkthroughTests : PersonalityTestFixture
    {
        private const string ScenePath = "Assets/Scenes/Level01.unity";
        private const int FullJumpSteps = 20;

        private PersonalityRoster roster;
        private CharacterAbilities abilities;
        private int stepsPlayed;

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

            yield return Walk(44f, new RunJump(20.8f, FullJumpSteps), new RunJump(33.2f, FullJumpSteps));
            yield return Walk(57f, new RunJump(45.3f, FullJumpSteps));
            Assert.AreEqual(1.2f, FeetHeight(), 0.2f, "The character stands after the first void.");

            yield return StabilizeAndCross("Bridge Safe", 72f);
            yield return StabilizeAndCross("Bridge Void", 90f, 74f);
            Assert.AreEqual(1.2f, FeetHeight(), 0.2f, "The character stands after the void bridge.");

            yield return Walk(103f, new RunJump(96.2f, FullJumpSteps));
            yield return StabilizeAndCross("Bridge Combined", 125.5f, 103f, new RunJump(119.3f, FullJumpSteps));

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

        private IEnumerator LoadLevel()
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
            roster = Object.FindAnyObjectByType<PersonalityRoster>();
            stepsPlayed = 0;

            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return Steps(10);
            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(3f, body.position.x, 0.2f, "The character starts at the beginning of the room.");
        }

        // Stabilizes the bridge from where the character stands, waits until it is solid and walks on.
        private IEnumerator StabilizeAndCross(string bridgeName, float targetX, float standX = -1f, params RunJump[] jumps)
        {
            var bridge = GameObject.Find(bridgeName).GetComponent<FragmentedStructure>();

            if (standX > 0f)
            {
                yield return Walk(standX);
            }

            Stick(0f);
            yield return StepsUntil(() => abilities.Stabilize.CooldownLeft <= 0f, 100);
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return StepsUntil(() => bridge.IsSolid, 200);
            Assert.IsTrue(bridge.IsSolid, bridgeName + " becomes solid.");

            yield return Walk(targetX, jumps);
            Assert.IsTrue(motor.IsGrounded, "The character is on the ground after " + bridgeName + ".");
        }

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
                stepsPlayed++;
            }

            Button(false);
            Stick(0f);
            yield return Steps(8);
            yield return StepsUntil(() => motor.IsGrounded, 100);
        }

        private IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames; frame++)
            {
                yield return new WaitForFixedUpdate();
                stepsPlayed++;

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
    }
}
