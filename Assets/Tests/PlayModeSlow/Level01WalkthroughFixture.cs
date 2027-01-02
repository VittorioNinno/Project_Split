using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace ProjectSplit.Character.Tests
{
    // Loads Level01 and gives the tests a player that is moved by scripted input, like a real player would.
    public abstract class Level01WalkthroughFixture : PersonalityTestFixture
    {
        protected const string ScenePath = "Assets/Scenes/Level01.unity";
        protected const int FullJumpSteps = 20;

        // A jump with a double jump: the button is held to the top, released for a moment and pressed again.
        protected const string DoubleJump = "####################...################";

        protected PersonalityRoster roster;
        protected CharacterAbilities abilities;
        protected int stepsPlayed;
        protected int respawnCount;

        protected IEnumerator LoadLevel()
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
            respawnCount = 0;
            player.GetComponent<FallRespawn>().Respawned += () => respawnCount++;

            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return Steps(10);
            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(3f, body.position.x, 0.2f, "The character starts at the beginning of the room.");
        }

        // Plays the first room with the Perfectionist and ends on the last plateau.
        protected IEnumerator PlayFirstRoom()
        {
            yield return Walk(44f, new RunJump(20.8f, FullJumpSteps), new RunJump(33.2f, FullJumpSteps));
            yield return Walk(57f, new RunJump(45.3f, FullJumpSteps));
            Assert.AreEqual(1.2f, FeetHeight(), 0.2f, "The character stands after the first void.");

            yield return StabilizeAndCross("Bridge Safe", 72f);
            yield return StabilizeAndCross("Bridge Void", 90f, 74f);
            Assert.AreEqual(1.2f, FeetHeight(), 0.2f, "The character stands after the void bridge.");

            yield return Walk(103f, new RunJump(96.2f, FullJumpSteps));
            yield return StabilizeAndCross("Bridge Combined", 125.5f, 103f, new RunJump(119.3f, FullJumpSteps));
        }

        // Places the character on the ground at a position, with nothing pressed, and makes it the respawn.
        // It waits a few steps, so the motor has taken the new position before the test goes on.
        protected IEnumerator PlaceOnGround(float x, float feetHeight)
        {
            Stick(0f);
            Button(false);
            float capsuleHeight = player.GetComponent<CapsuleCollider>().height;
            var position = new Vector3(x, feetHeight + capsuleHeight * 0.5f + 0.03f, 0f);
            motor.Teleport(position);
            player.GetComponent<FallRespawn>().SetRespawnPosition(position);

            yield return Steps(3);
            Assert.AreEqual(x, body.position.x, 0.5f, "The character is where it was placed.");
        }

        // Switches with a shoulder button and checks the personality that is worn afterwards.
        protected IEnumerator SwitchTo(GamepadButton button, string expectedName)
        {
            yield return PressShoulder(button);
            Assert.AreEqual(expectedName, personalityBody.Current.personalityName);
        }

        // Stabilizes the bridge from where the character stands, waits until it is solid and walks on.
        protected IEnumerator StabilizeAndCross(string bridgeName, float targetX, float standX = -1f, params RunJump[] jumps)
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

        // Runs right to a position. Each jump starts when the character passes its position and plays its button pattern.
        protected IEnumerator Walk(float targetX, params RunJump[] jumps)
        {
            int next = 0;
            string pattern = null;
            int index = 0;

            for (int step = 0; step < 3000 && body.position.x < targetX; step++)
            {
                Stick(1f);

                if (next < jumps.Length && body.position.x >= jumps[next].X)
                {
                    pattern = jumps[next].Pattern;
                    index = 0;
                    next++;
                }

                Button(pattern != null && index < pattern.Length && pattern[index] == '#');
                index++;
                yield return Steps(1);
                stepsPlayed++;
            }

            Button(false);
            Stick(0f);
            yield return Steps(8);
            yield return StepsUntil(() => motor.IsGrounded, 100);
        }

        // Plays a button pattern while pushing the stick one way. A hash is a pressed button, a dot a released one.
        protected IEnumerator PlayPattern(string pattern, float stick)
        {
            foreach (char state in pattern)
            {
                Stick(stick);
                Button(state == '#');
                yield return Steps(1);
                stepsPlayed++;
            }

            Button(false);
        }

        // Climbs a well by jumping from wall to wall, the way a player does: the jump key is pressed again
        // each time a wall is touched, and the stick points to the other wall. It stops on the ground beyond exitX.
        protected IEnumerator ClimbWell(float exitX, int maxSteps = 600)
        {
            int aim = 1;
            bool held = false;

            for (int step = 0; step < maxSteps; step++)
            {
                bool jump;
                int contact = abilities.WallJump.ContactSide;

                if (motor.IsGrounded)
                {
                    if (body.position.x > exitX)
                    {
                        break;
                    }

                    jump = !held;
                }
                else if (contact != 0 && contact == aim)
                {
                    jump = !held;
                    if (jump)
                    {
                        aim = -aim;
                    }
                }
                else
                {
                    jump = motor.Velocity.y > 0f;
                }

                Stick(aim);
                Button(jump);
                held = jump;
                yield return Steps(1);
                stepsPlayed++;
            }

            Button(false);
            Stick(0f);
            yield return Steps(5);
        }

        protected IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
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

        protected static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }

        protected readonly struct RunJump
        {
            public RunJump(float x, int holdSteps) : this(x, new string('#', holdSteps))
            {
            }

            public RunJump(float x, string pattern)
            {
                X = x;
                Pattern = pattern;
            }

            public float X { get; }
            public string Pattern { get; }
        }
    }
}
