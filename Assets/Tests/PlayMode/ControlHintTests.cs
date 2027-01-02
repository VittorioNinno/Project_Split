using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // A control hint shows the name of a key until the action is used the required number of times, and never again after that.
    public class ControlHintTests : PersonalityTestFixture
    {
        private const string Action = "Ability";

        private ControlHintZone zone;
        private ControlHintStyle style;

        [TearDown]
        public void DestroyStyle()
        {
            if (style != null)
            {
                Object.DestroyImmediate(style);
            }
        }

        [UnityTest]
        public IEnumerator ItShowsTheKeyNameWhenTheCharacterEntersAndHidesItWhenTheActionIsUsed()
        {
            yield return StartInsideTheZone();

            Assert.IsTrue(zone.IsShowing);
            Assert.IsTrue(zone.Label.gameObject.activeSelf);
            Assert.IsNotEmpty(zone.Label.text, "The label shows the name of a key.");

            AbilityButton(true);
            yield return Steps(3);
            AbilityButton(false);
            yield return Steps(3);

            Assert.IsFalse(zone.IsShowing);
            Assert.IsTrue(zone.IsDone);
            Assert.IsFalse(zone.Label.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator LeavingWithoutUsingTheActionShowsItAgainOnReturn()
        {
            yield return StartInsideTheZone();
            Assert.IsTrue(zone.IsShowing);

            motor.Teleport(new Vector3(20f, 1.05f, 0f));
            yield return Steps(5);
            Assert.IsFalse(zone.IsShowing);
            Assert.IsFalse(zone.IsDone, "The hint is not finished until the action is used.");

            motor.Teleport(new Vector3(0f, 1.05f, 0f));
            yield return Steps(8);
            Assert.IsTrue(zone.IsShowing);
            Assert.IsTrue(zone.Label.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ItIsNotShownAgainOnceTheActionWasUsed()
        {
            yield return StartInsideTheZone();

            AbilityButton(true);
            yield return Steps(3);
            AbilityButton(false);
            yield return Steps(3);
            Assert.IsTrue(zone.IsDone);

            motor.Teleport(new Vector3(20f, 1.05f, 0f));
            yield return Steps(5);
            motor.Teleport(new Vector3(0f, 1.05f, 0f));
            yield return Steps(8);

            Assert.IsFalse(zone.IsShowing, "A used hint never comes back.");
            Assert.IsFalse(zone.Label.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ItStaysHiddenWhileTheCharacterIsOutside()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(20f, 1.05f, 0f), perfectionist);
            BuildZone(new Vector3(0f, 2.5f, 0f));
            yield return Settle();
            yield return Steps(5);

            Assert.IsFalse(zone.IsShowing);
            Assert.IsFalse(zone.Label.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AHintThatNeedsTwoPressesEndsOnTheSecondOne()
        {
            yield return StartInsideTheZone(2);
            StringAssert.EndsWith("x2", zone.Label.text);

            yield return Press();
            Assert.IsTrue(zone.IsShowing, "One press does not end the hint.");

            yield return Press();
            Assert.IsTrue(zone.IsDone);
            Assert.IsFalse(zone.Label.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator LeavingTheZoneStartsTheCountOfPressesAgain()
        {
            yield return StartInsideTheZone(2);
            yield return Press();

            motor.Teleport(new Vector3(20f, 1.05f, 0f));
            yield return Steps(5);
            motor.Teleport(new Vector3(0f, 1.05f, 0f));
            yield return Steps(8);
            Assert.IsTrue(zone.IsShowing);

            yield return Press();
            Assert.IsTrue(zone.IsShowing, "The press made before leaving is forgotten.");
        }

        [UnityTest]
        public IEnumerator AZoneWithoutAnInputIsDisabledWithAnError()
        {
            var zoneObject = new GameObject("Hint");
            created.Add(zoneObject);
            zoneObject.SetActive(false);
            zoneObject.AddComponent<BoxCollider>().isTrigger = true;
            var built = zoneObject.AddComponent<ControlHintZone>();

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("needs an input, a label and a style"));
            zoneObject.SetActive(true);
            yield return null;

            Assert.IsFalse(built.enabled);
        }

        private IEnumerator Press()
        {
            AbilityButton(true);
            yield return Steps(3);
            AbilityButton(false);
            yield return Steps(3);
        }

        private IEnumerator StartInsideTheZone(int requiredPresses = 1)
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            BuildZone(new Vector3(0f, 2.5f, 0f), requiredPresses);
            yield return Settle();
            yield return Steps(5);
        }

        private void BuildZone(Vector3 position, int requiredPresses = 1)
        {
            style = ScriptableObject.CreateInstance<ControlHintStyle>();
            style.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var zoneObject = new GameObject("Hint");
            created.Add(zoneObject);
            zoneObject.SetActive(false);
            zoneObject.transform.position = position;
            var area = zoneObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.size = new Vector3(6f, 5f, 8f);

            var labelObject = new GameObject("Label", typeof(TextMesh));
            labelObject.transform.SetParent(zoneObject.transform, false);

            zone = zoneObject.AddComponent<ControlHintZone>();
            SetField(zone, "input", playerInput);
            SetField(zone, "label", labelObject.GetComponent<TextMesh>());
            SetField(zone, "style", style);
            SetField(zone, "actionName", Action);
            SetField(zone, "requiredPresses", requiredPresses);
            zoneObject.SetActive(true);
        }
    }
}
