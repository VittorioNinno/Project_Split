using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The roster decides which personalities the player can switch to, and the unlock points fill it during the level.
    public class PersonalityRosterTests : PersonalityTestFixture
    {
        private PersonalityRoster roster;

        [Test]
        public void ItStartsWithTheListedPersonalitiesOnly()
        {
            roster = BuildRoster(perfectionist);

            Assert.IsTrue(roster.IsUnlocked(perfectionist));
            Assert.IsFalse(roster.IsUnlocked(child));
            Assert.IsFalse(roster.IsUnlocked(protector));
            Assert.AreEqual(1, roster.Unlocked.Count);
        }

        [Test]
        public void UnlockingRaisesTheEventOnceAndIgnoresRepeatsAndMissingPersonalities()
        {
            roster = BuildRoster(perfectionist);
            int raised = 0;
            PersonalityDefinition last = null;
            roster.PersonalityUnlocked += unlocked =>
            {
                raised++;
                last = unlocked;
            };

            Assert.IsTrue(roster.Unlock(child));
            Assert.IsFalse(roster.Unlock(child));
            Assert.IsFalse(roster.Unlock(perfectionist));
            Assert.IsFalse(roster.Unlock(null));

            Assert.AreEqual(1, raised);
            Assert.AreSame(child, last);
            Assert.IsTrue(roster.IsUnlocked(child));
        }

        [UnityTest]
        public IEnumerator TheSwitcherSkipsThePersonalitiesThatAreStillLocked()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            roster = BuildRoster(perfectionist);
            SetField(player.GetComponent<PersonalitySwitcher>(), "roster", roster);
            yield return SettleAndResetCounters();

            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(perfectionist);
            yield return PressShoulder(GamepadButton.LeftShoulder);
            AssertCurrent(perfectionist);

            roster.Unlock(protector);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(protector);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(perfectionist);

            roster.Unlock(child);
            yield return PressShoulder(GamepadButton.RightShoulder);
            AssertCurrent(child);
        }

        [UnityTest]
        public IEnumerator AnUnlockPointUnlocksItsPersonalityOnceAndKeepsItAfterARespawn()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            roster = BuildRoster(perfectionist);
            yield return SettleAndResetCounters();

            PersonalityUnlockPoint point = BuildUnlockPoint(new Vector3(10f, 1f, 0f), child, out Transform marker);
            int taken = 0;
            point.Taken += _ => taken++;
            Assert.IsFalse(roster.IsUnlocked(child));

            player.GetComponent<CharacterMotor>().Teleport(new Vector3(10f, 1.05f, 0f));
            yield return Steps(5);

            Assert.IsTrue(roster.IsUnlocked(child));
            Assert.IsTrue(point.IsTaken);
            player.GetComponent<CharacterMotor>().Teleport(new Vector3(-10f, 1.05f, 0f));
            yield return Steps(3);
            player.GetComponent<CharacterMotor>().Teleport(new Vector3(10f, 1.05f, 0f));
            yield return Steps(3);

            Assert.AreEqual(1, taken);
            Assert.IsTrue(roster.IsUnlocked(child), "The unlock is kept after the character moves away and returns.");

            yield return new WaitForSeconds(1f);
            Assert.IsFalse(marker.gameObject.activeSelf, "The marker shrinks away after the unlock.");
        }

        [UnityTest]
        public IEnumerator AnUnlockPointWithoutARosterIsDisabledWithAnError()
        {
            var pointObject = new GameObject("Unlock");
            created.Add(pointObject);
            pointObject.SetActive(false);
            pointObject.AddComponent<BoxCollider>().isTrigger = true;
            var point = pointObject.AddComponent<PersonalityUnlockPoint>();
            SetField(point, "personality", child);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("needs a roster and a personality"));
            pointObject.SetActive(true);
            yield return null;

            Assert.IsFalse(point.enabled);
        }

        private PersonalityRoster BuildRoster(params PersonalityDefinition[] unlockedAtStart)
        {
            var rosterObject = new GameObject("Roster");
            created.Add(rosterObject);
            rosterObject.SetActive(false);
            var built = rosterObject.AddComponent<PersonalityRoster>();
            SetField(built, "unlockedAtStart", unlockedAtStart);
            rosterObject.SetActive(true);
            return built;
        }

        private PersonalityUnlockPoint BuildUnlockPoint(Vector3 position, PersonalityDefinition personality, out Transform marker)
        {
            var pointObject = new GameObject("Unlock");
            created.Add(pointObject);
            pointObject.SetActive(false);
            pointObject.transform.position = position;
            var area = pointObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = new Vector3(2f, 4f, 8f);

            marker = new GameObject("Marker").transform;
            marker.SetParent(pointObject.transform, false);

            var point = pointObject.AddComponent<PersonalityUnlockPoint>();
            SetField(point, "roster", roster);
            SetField(point, "personality", personality);
            SetField(point, "marker", marker);
            pointObject.SetActive(true);
            return point;
        }
    }
}
