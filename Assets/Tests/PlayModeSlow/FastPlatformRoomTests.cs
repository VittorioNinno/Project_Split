using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Plays the three fast platforms of the prototype room: the windows to stop them, the crossing with Stabilize,
    // the retry after a wrong stop and the failure of every attempt to cross without Stabilize.
    // These tests are slow: run them before a commit with the Slow category.
    [Category("Slow")]
    public class FastPlatformRoomTests : PersonalityTestFixture
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";
        private const float Step = 0.02f;
        private const float MinimumWindow = 0.35f;
        private const float HopUp = 2.2f;
        private const float HopDown = 5f;
        private const float PlatformThickness = 0.5f;
        private const float PlatformHalfWidth = 3.5f;
        private const float LaneBottom = 7.5f;
        private const float LaneTop = 32.5f;
        private const float GridStep = 0.1f;

        private string lastStop = "";
        private string wrongInfo = "";
        private readonly System.Text.StringBuilder jumpTrace = new System.Text.StringBuilder();
        private PersonalityDefinition[] personalities;
        private CharacterAbilities abilities;
        private MovingPlatform[] fast;
        private float ledgeEdge;
        private float farTop;
        private float farEdge;
        private float brake;
        private float radius;

        private struct Sample
        {
            public float Top;
            public float Velocity;
            public bool Reversing;
        }

        // Windows

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPassageOffersAWindowOfAtLeastThirtyFiveHundredthsToStopEachPlatformAtAReachablePoint()
        {
            yield return LoadRoom();
            List<Sample>[] recorded = null;
            yield return Record(700, value => recorded = value);

            List<List<Sample>>[] passes = new List<List<Sample>>[3];
            for (int i = 0; i < 3; i++)
            {
                passes[i] = SplitIntoPasses(recorded[i]);
                Assert.GreaterOrEqual(passes[i].Count, 5, fast[i].name + " must be recorded over several passages.");
            }

            // From the last platform backwards: a stop is good when the next platform still has a long enough window from it.
            var validLast = new System.Func<float, bool>(top => top >= farTop - HopUp);
            System.Func<float, bool> validSecondStop = ValidFrom(passes[2], fast[2], validLast);
            System.Func<float, bool> validFirstStop = ValidFrom(passes[1], fast[1], validSecondStop);

            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;
            float shortest = float.MaxValue;
            string all = "";
            foreach (List<Sample> pass in passes[0])
            {
                float window = WindowDuration(pass, fast[0], ledgeTop, ledgeEdge - 0.5f, validFirstStop);
                all += window.ToString("F2") + "(" + Mathf.Sign(pass[0].Velocity) + ") ";
                shortest = Mathf.Min(shortest, window);
            }

            Assert.GreaterOrEqual(shortest, MinimumWindow, "First platform, from the ledge. Windows: " + all);

            foreach (float standTop in new[] { 17f, 19f, 20f, 21f, 22f })
            {
                if (!validFirstStop(standTop))
                {
                    continue;
                }

                float secondShortest = MinimumWindowOver(passes[1], fast[1], standTop, fast[0], validSecondStop);
                Assert.GreaterOrEqual(secondShortest, MinimumWindow, "Second platform, from the first at height " + standTop);

                foreach (float thirdStandTop in new[] { standTop - 2f, standTop, standTop + 2f })
                {
                    if (validSecondStop(thirdStandTop))
                    {
                        float thirdShortest = MinimumWindowOver(passes[2], fast[2], thirdStandTop, fast[1], validLast);
                        Assert.GreaterOrEqual(thirdShortest, MinimumWindow, "Third platform, from the second at height " + thirdStandTop);
                    }
                }
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheNextWindowComesBeforeThePlatformUnderTheCharacterStartsAgain()
        {
            yield return LoadRoom();
            List<Sample>[] recorded = null;
            yield return Record(700, value => recorded = value);

            float hold = fast[0].Stability.ownDuration;
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;
            var passes = SplitIntoPasses(recorded[0]);

            float longestWait = LongestWait(recorded[0], fast[0], ledgeTop, ledgeEdge - 0.5f);
            Assert.Less(longestWait, hold - 1f, "There is always time to wait for a window, stop the platform and jump.");
            Assert.Greater(passes.Count, 3);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator StoppingInsideTheWindowPutsThePlatformWhereThePredictionSays()
        {
            yield return LoadRoom();
            MovingPlatform platform = fast[0];
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;

            float predicted = 0f;
            for (int frame = 0; frame < 400; frame++)
            {
                yield return new WaitForFixedUpdate();
                float top = platform.PlannedPosition.y + PlatformThickness * 0.5f;
                float stop = top + Mathf.Sign(platform.Velocity.y) * brake;
                if (Mathf.Abs(platform.Velocity.y) > 13f && stop > ledgeTop - 1f && stop < ledgeTop + 1.5f && InReach(ledgeEdge - 0.5f, ledgeTop, platform, top))
                {
                    predicted = stop;
                    platform.Stabilize(4f);
                    break;
                }
            }

            Assert.AreNotEqual(0f, predicted, "A good moment must come.");
            yield return StepsUntil(() => platform.State == StabilityState.Stable, 60);
            Assert.AreEqual(predicted, platform.PlannedPosition.y + PlatformThickness * 0.5f, 0.3f);
        }

        // The view

        [UnityTest, Timeout(600000)]
        public IEnumerator FromTheLedgeTheCameraShowsAllThreeLanesAndFromTheFirstStoppedPlatformTheNextOne()
        {
            yield return LoadRoom();
            var zone = GameObject.Find("Camera Zone Gap 5").GetComponent<ProjectSplit.CameraRig.CameraZone>();
            var virtualCamera = Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
            float fieldOfView = virtualCamera.Lens.FieldOfView;
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;

            Vector2 onLedge = new Vector2(ledgeEdge - 0.5f, ledgeTop + 1f);
            CameraFrame fromLedge = CameraFrame.Create(onLedge + zone.Settings.Offset, zone.Settings.Distance, fieldOfView, 16f / 9f);
            foreach (MovingPlatform platform in fast)
            {
                Assert.IsTrue(fromLedge.Contains(LaneBox(platform), 0.02f), platform.name + " is in view from the ledge.");
            }

            Bounds first = fast[0].GetComponent<Collider>().bounds;
            Vector2 onFirst = new Vector2(first.max.x - 0.5f, 20f + 1f);
            CameraFrame fromFirst = CameraFrame.Create(onFirst + zone.Settings.Offset, zone.Settings.Distance, fieldOfView, 16f / 9f);
            Assert.IsTrue(fromFirst.Contains(LaneBox(fast[1]), 0.02f), "The second platform is in view from the first.");

            Bounds second = fast[1].GetComponent<Collider>().bounds;
            Vector2 onSecond = new Vector2(second.max.x - 0.5f, 20f + 1f);
            CameraFrame fromSecond = CameraFrame.Create(onSecond + zone.Settings.Offset, zone.Settings.Distance, fieldOfView, 16f / 9f);
            Assert.IsTrue(fromSecond.Contains(LaneBox(fast[2]), 0.02f), "The third platform is in view from the second.");
            Assert.IsTrue(fromSecond.Contains(GameObject.Find("Fast Far Platform").GetComponent<Collider>().bounds, 0.02f), "The far platform is in view from the second.");
        }

        // The crossing

        [UnityTest, Timeout(600000)]
        public IEnumerator PerfectionistCrossesByStoppingTheThreePlatformsAtTheRightMoment()
        {
            yield return LoadRoom();
            yield return PlaceOnTheLedge();

            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;
            float standTop = ledgeTop;
            float standX = ledgeEdge - 0.5f;
            MovingPlatform current = null;

            var timeline = new System.Text.StringBuilder();
            for (int index = 0; index < fast.Length; index++)
            {
                MovingPlatform next = fast[index];
                timeline.Append("wait" + index + "@" + Time.fixedTime.ToString("F2") + " ");
                yield return StopAtTheRightMoment(next, standTop, standX, current);
                timeline.Append("stopped@" + Time.fixedTime.ToString("F2") + " ");
                Assert.AreEqual(StabilityState.Stable, next.State, next.name + " is stopped.");
                Assert.AreEqual(standTop - 0.7f, next.PlannedPosition.y + PlatformThickness * 0.5f, 2.5f, next.name + " is stopped within the hop of the character, stand top " + standTop + " " + lastStop);

                yield return JumpOnto(next);
                timeline.Append("landed@" + Time.fixedTime.ToString("F2") + " ");
                Assert.IsTrue(motor.IsGrounded, timeline + "The character stands on " + next.name + ". Position " + body.position + ", top of the platform " + (next.PlannedPosition.y + PlatformThickness * 0.5f) + ", state " + next.State + ", previous " + (current != null ? current.State + " top " + (current.PlannedPosition.y + PlatformThickness * 0.5f) + " left " + current.StableTimeLeft : "none") + ", jump " + jumpTrace + ", platform x " + next.GetComponent<Collider>().bounds.min.x + ".." + next.GetComponent<Collider>().bounds.max.x);
                Assert.AreSame(next, motor.Platform);
                if (current != null)
                {
                    Assert.Greater(current.StableTimeLeft, 0.5f, "There was time to spare on the platform left behind.");
                }

                current = next;
                standTop = next.PlannedPosition.y + PlatformThickness * 0.5f;
                standX = next.GetComponent<Collider>().bounds.max.x - 0.5f;
                yield return WalkRightTo(standX);
            }

            yield return PositionAt(standX);
            Stick(1f);
            Button(true);
            yield return StepsUntil(() => motor.IsGrounded && body.position.x > farEdge + 0.5f && motor.Platform == null, 120);
            Button(false);
            Stick(0f);

            Assert.IsTrue(motor.IsGrounded);
            Assert.AreEqual(farTop, FeetHeight(), 0.3f, "The character stands on the far platform.");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AWrongStopCanBeTriedAgainWithinFourSecondsWithoutDying()
        {
            yield return LoadRoom();
            yield return PlaceOnTheLedge();

            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;
            yield return StopAtTheRightMoment(fast[0], ledgeTop, ledgeEdge - 0.5f, null);
            yield return JumpOnto(fast[0]);
            Bounds first = fast[0].GetComponent<Collider>().bounds;
            float standTop = fast[0].PlannedPosition.y + PlatformThickness * 0.5f;
            yield return WalkRightTo(first.max.x - 0.5f);

            // A stop too high to be reached: the second platform is in reach of the ability but out of reach of the jump.
            MovingPlatform second = fast[1];
            bool stopped = false;
            float stopTime = 0f;
            for (int frame = 0; frame < 600 && !stopped; frame++)
            {
                yield return new WaitForFixedUpdate();
                float top = second.PlannedPosition.y + PlatformThickness * 0.5f + second.Velocity.y * Step;
                float stop = top + Mathf.Sign(second.Velocity.y) * brake;
                if (stop > standTop + HopUp + 1.5f && InReach(body.position.x, FeetHeight(), second, top, 0.7f) && abilities.Stabilize.CooldownLeft <= 0f)
                {
                    stopTime = Time.fixedTime;
                    wrongInfo = "top " + top.ToString("F2") + " v " + second.Velocity.y.ToString("F1") + " stop " + stop.ToString("F2") + " standTop " + standTop.ToString("F2");
                    yield return UseAbility();
                    stopped = true;
                }
            }

            Assert.IsTrue(stopped);
            int waited = 0;
            while (second.State == StabilityState.Unstable && waited < 60)
            {
                yield return Steps(1);
                waited++;
            }

            wrongInfo += " waited " + waited + " cooldown " + abilities.Stabilize.CooldownLeft + " grounded " + motor.IsGrounded + " platform " + motor.Platform + " state " + second.State;
            yield return StepsUntil(() => second.State == StabilityState.Stable, 40);
            Assert.Greater(second.PlannedPosition.y + PlatformThickness * 0.5f, standTop + HopUp, "The stop is too high to be reached. " + wrongInfo);

            // The character goes to the far end of the first platform, out of reach of the second one, and keeps it stable.
            float leftEnd = first.min.x + 0.6f;
            Assert.Greater(second.GetComponent<Collider>().bounds.min.x - leftEnd, radius, "The far end of the platform is out of the reach of the next one.");
            yield return WalkLeftTo(leftEnd);

            float secondStableLeft = second.StableTimeLeft;
            bool secondMoving = false;
            for (int frame = 0; frame < 400 && !secondMoving; frame++)
            {
                if (abilities.Stabilize.CooldownLeft <= 0f && fast[0].StableTimeLeft < 1.5f)
                {
                    yield return UseAbility();
                    Assert.Less(second.StableTimeLeft, secondStableLeft + 0.01f, "The second platform is not kept stopped by the ability used at the far end.");
                }

                yield return Steps(1);
                secondStableLeft = second.StableTimeLeft;
                secondMoving = second.State == StabilityState.Unstable && second.CurrentSpeed > 13.9f;
                Assert.AreSame(fast[0], motor.Platform, "The character is still on the first platform.");
            }

            Assert.IsTrue(secondMoving);
            Assert.LessOrEqual(Time.fixedTime - stopTime, 4.1f, "The wrong stop is over in about four seconds.");

            // And the next try works.
            yield return WalkRightTo(first.max.x - 0.5f);
            yield return StopAtTheRightMoment(second, standTop, first.max.x - 0.5f, fast[0]);
            yield return JumpOnto(second);
            Assert.AreSame(second, motor.Platform);
        }

        // Without Stabilize

        [UnityTest, Timeout(1200000)]
        public IEnumerator HoppingAcrossTheFastPlatformsWithoutStabilizeFailsForEveryPersonalityAndAbility()
        {
            yield return LoadRoom();
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;

            foreach (PersonalityDefinition personality in personalities)
            {
                foreach (int jumpPeriod in new[] { 6, 12, 20 })
                {
                    foreach (int abilityPeriod in new[] { 0, 30 })
                    {
                        Assert.IsTrue(personalityBody.TrySwitchTo(personality));
                        motor.Teleport(new Vector3(ledgeEdge - 1f, ledgeTop + personality.capsuleHeight * 0.5f + 0.05f, 0f));
                        yield return Steps(5);

                        var path = new System.Text.StringBuilder();
                        for (int frame = 0; frame < 300; frame++)
                        {
                            Stick(1f);
                            Button(frame % jumpPeriod < jumpPeriod / 2);
                            AbilityButton(abilityPeriod > 0 && personality != perfectionist && frame % abilityPeriod < 2);
                            yield return Steps(1);

                            if (frame % 6 == 0)
                            {
                                path.Append(frame).Append(':').Append(body.position.x.ToString("F1")).Append(',').Append(body.position.y.ToString("F1")).Append(' ');
                            }

                            Assert.IsFalse(motor.Platform != null && IsFast(motor.Platform), personality.personalityName + " stood on a fast platform.");
                            Assert.IsFalse(motor.IsGrounded && body.position.x > farEdge, personality.personalityName + " reached the far platform with jumps " + jumpPeriod + " and ability " + abilityPeriod + ". " + path);
                        }

                        Button(false);
                        AbilityButton(false);
                        Stick(0f);
                    }
                }
            }
        }

        // The room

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

            fast = new[]
            {
                GameObject.Find("Fast Platform 1").GetComponent<MovingPlatform>(),
                GameObject.Find("Fast Platform 2").GetComponent<MovingPlatform>(),
                GameObject.Find("Fast Platform 3").GetComponent<MovingPlatform>()
            };

            ledgeEdge = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.x;
            Bounds far = GameObject.Find("Fast Far Platform").GetComponent<Collider>().bounds;
            farTop = far.max.y;
            farEdge = far.min.x;
            brake = fast[0].Speed * fast[0].Stability.settleDuration * 0.5f;
            radius = abilities.StabilizeAbility != null ? abilities.StabilizeAbility.radius : 6f;

            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return Steps(10);
        }

        private static PersonalityDefinition Load(string personalityName)
        {
            return AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/" + personalityName + ".asset");
        }

        private IEnumerator PlaceOnTheLedge()
        {
            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            float ledgeTop = GameObject.Find("Ledge").GetComponent<Collider>().bounds.max.y;
            motor.Teleport(new Vector3(ledgeEdge - 3f, ledgeTop + perfectionist.capsuleHeight * 0.5f + 0.05f, 0f));
            yield return StepsUntil(() => motor.IsGrounded, 100);
            yield return StepsUntil(() => abilities.Stabilize.CooldownLeft <= 0f, 100);
            yield return PositionAt(ledgeEdge - 0.6f);
        }

        // Waits for a moment in which a stop puts the platform within the hop of the character, then uses the ability.
        private IEnumerator StopAtTheRightMoment(MovingPlatform next, float standTop, float standX, MovingPlatform keepStable)
        {
            float lead = 1f * Step;
            for (int frame = 0; frame < 900; frame++)
            {
                yield return new WaitForFixedUpdate();

                float top = next.PlannedPosition.y + PlatformThickness * 0.5f + next.Velocity.y * lead;
                float stop = top + Mathf.Sign(next.Velocity.y) * brake;
                bool good = Mathf.Abs(next.Velocity.y) > 13f && stop > standTop - 2.5f && stop < standTop + 1f && InReach(body.position.x, FeetHeight(), next, top, 0.3f);

                if (good && abilities.Stabilize.CooldownLeft <= 0f)
                {
                    float nowTop = next.PlannedPosition.y + PlatformThickness * 0.5f;
                    float startTime = Time.fixedTime;
                    yield return UseAbility();
                    lastStop = "now " + nowTop.ToString("F2") + " v " + next.Velocity.y.ToString("F1") + " predicted stop " + stop.ToString("F2") + " pressed for " + (Time.fixedTime - startTime).ToString("F2") + " top after ability " + (next.PlannedPosition.y + PlatformThickness * 0.5f).ToString("F2") + " state " + next.State;
                    yield return StepsUntil(() => next.State == StabilityState.Stable, 40);
                    yield break;
                }
            }

            Assert.Fail("No good moment to stop " + next.name);
        }

        private IEnumerator JumpOnto(MovingPlatform target)
        {
            Stick(1f);
            Button(true);
            jumpTrace.Clear();
            for (int frame = 0; frame < 80 && motor.Platform != target; frame++)
            {
                if (frame % 4 == 0)
                {
                    jumpTrace.Append(body.position.x.ToString("F1")).Append(',').Append(body.position.y.ToString("F1")).Append(' ');
                }

                yield return new WaitForFixedUpdate();
            }

            Button(false);
            Stick(0f);
            yield return Steps(8);
        }

        // Runs to a place on the right and stops there, without waiting for the speed to settle.
        private IEnumerator WalkRightTo(float x)
        {
            Stick(1f);
            yield return StepsUntil(() => body.position.x >= x - 1f, 100);
            Stick(0f);
            yield return Steps(6);
        }

        private IEnumerator WalkLeftTo(float x)
        {
            Stick(-1f);
            yield return StepsUntil(() => body.position.x <= x + 1f, 100);
            Stick(0f);
            yield return Steps(6);
        }

        private IEnumerator UseAbility()
        {
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return Steps(1);
        }

        private IEnumerator PositionAt(float x)
        {
            Button(false);
            AbilityButton(false);
            for (int step = 0; step < 600; step++)
            {
                float distance = x - body.position.x;
                if (Mathf.Abs(distance) < 0.05f && Mathf.Abs(motor.Velocity.x) < 0.3f)
                {
                    break;
                }

                Stick(Mathf.Sign(distance) * Mathf.Clamp(Mathf.Abs(distance) * 0.6f + 0.15f, 0.2f, 1f));
                yield return Steps(1);
            }

            Stick(0f);
            yield return Steps(5);
        }

        private IEnumerator StepsUntil(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames; frame++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return new WaitForFixedUpdate();
            }
        }

        private bool IsFast(KinematicPlatform platform)
        {
            foreach (MovingPlatform candidate in fast)
            {
                if (candidate == platform)
                {
                    return true;
                }
            }

            return false;
        }

        // Windows

        private IEnumerator Record(int steps, System.Action<List<Sample>[]> done)
        {
            var samples = new[] { new List<Sample>(), new List<Sample>(), new List<Sample>() };
            for (int frame = 0; frame < steps; frame++)
            {
                yield return new WaitForFixedUpdate();
                for (int i = 0; i < fast.Length; i++)
                {
                    samples[i].Add(new Sample { Top = fast[i].PlannedPosition.y + PlatformThickness * 0.5f, Velocity = fast[i].Velocity.y });
                }
            }

            int settleSteps = Mathf.CeilToInt(fast[0].Stability.settleDuration / Step);
            foreach (List<Sample> list in samples)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Sample sample = list[i];
                    for (int ahead = 1; ahead <= settleSteps && i + ahead < list.Count; ahead++)
                    {
                        if (Mathf.Sign(list[i + ahead].Velocity) != Mathf.Sign(sample.Velocity))
                        {
                            sample.Reversing = true;
                        }
                    }

                    list[i] = sample;
                }
            }

            done(samples);
        }

        // The complete passages: runs of steps with the same direction, without the first and the last run.
        private static List<List<Sample>> SplitIntoPasses(List<Sample> samples)
        {
            var passes = new List<List<Sample>>();
            var run = new List<Sample>();
            foreach (Sample sample in samples)
            {
                if (run.Count > 0 && Mathf.Sign(run[0].Velocity) != Mathf.Sign(sample.Velocity))
                {
                    passes.Add(run);
                    run = new List<Sample>();
                }

                run.Add(sample);
            }

            if (passes.Count > 0)
            {
                passes.RemoveAt(0);
            }

            return passes;
        }

        private bool InReach(float standX, float standTop, MovingPlatform target, float triggerTop, float margin = 0f)
        {
            var box = new Bounds(new Vector3(target.PlannedPosition.x, triggerTop - PlatformThickness * 0.5f, 0f), new Vector3(PlatformHalfWidth * 2f, PlatformThickness, 8f));
            float centerHeight = personalities[0].capsuleHeight * 0.5f;
            Vector3 center = new Vector3(standX, standTop + centerHeight, 0f);
            return (box.ClosestPoint(center) - center).magnitude <= radius - margin;
        }

        private float WindowDuration(List<Sample> pass, MovingPlatform target, float standTop, float standX, System.Func<float, bool> valid)
        {
            int count = 0;
            foreach (Sample sample in pass)
            {
                float stop = sample.Top + Mathf.Sign(sample.Velocity) * brake;
                bool hop = stop - standTop <= HopUp && stop - standTop >= -HopDown;
                if (!sample.Reversing && hop && InReach(standX, standTop, target, sample.Top) && valid(stop))
                {
                    count++;
                }
            }

            return count * Step;
        }

        private float MinimumWindowOver(List<List<Sample>> passes, MovingPlatform target, float standTop, MovingPlatform standing, System.Func<float, bool> valid)
        {
            float standX = standing.GetComponent<Collider>().bounds.max.x - 0.5f;
            float shortest = float.MaxValue;
            foreach (List<Sample> pass in passes)
            {
                shortest = Mathf.Min(shortest, WindowDuration(pass, target, standTop, standX, valid));
            }

            return shortest;
        }

        // A stop height of the platform where the character stands is good when every passage of the next one has a long enough window.
        private System.Func<float, bool> ValidFrom(List<List<Sample>> nextPasses, MovingPlatform next, System.Func<float, bool> validNext)
        {
            MovingPlatform standing = fast[System.Array.IndexOf(fast, next) - 1];
            int cells = Mathf.RoundToInt((LaneTop - LaneBottom) / GridStep) + 1;
            var good = new bool[cells];
            for (int i = 0; i < cells; i++)
            {
                good[i] = MinimumWindowOver(nextPasses, next, LaneBottom + i * GridStep, standing, validNext) >= MinimumWindow;
            }

            return top =>
            {
                int index = Mathf.Clamp(Mathf.RoundToInt((top - LaneBottom) / GridStep), 0, cells - 1);
                return good[index];
            };
        }

        // The longest time in which no window is open, for a character standing at a height and a place.
        private float LongestWait(List<Sample> samples, MovingPlatform target, float standTop, float standX)
        {
            float longest = 0f;
            float lastOpen = -1f;
            for (int i = 0; i < samples.Count; i++)
            {
                Sample sample = samples[i];
                float stop = sample.Top + Mathf.Sign(sample.Velocity) * brake;
                bool hop = stop - standTop <= HopUp && stop - standTop >= -HopDown;
                if (!sample.Reversing && hop && InReach(standX, standTop, target, sample.Top))
                {
                    if (lastOpen >= 0f)
                    {
                        longest = Mathf.Max(longest, (i - lastOpen) * Step);
                    }

                    lastOpen = i;
                }
            }

            return longest;
        }

        // Everything a platform can cover, from the lowest to the highest point of its lane.
        private static Bounds LaneBox(MovingPlatform platform)
        {
            Bounds bounds = platform.GetComponent<Collider>().bounds;
            Vector3 center = new Vector3(bounds.center.x, (LaneBottom + LaneTop) * 0.5f - PlatformThickness * 0.5f, 0f);
            return new Bounds(center, new Vector3(bounds.size.x, LaneTop - LaneBottom + PlatformThickness, bounds.size.z));
        }
    }
}
