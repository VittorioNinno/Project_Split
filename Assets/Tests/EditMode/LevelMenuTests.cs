using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor.Tests
{
    // The menu commands and the Inspector warnings of the roster, the unlock point and the control hints.
    public class LevelMenuTests
    {
        private GameObject created;

        [TearDown]
        public void DestroyCreated()
        {
            if (created != null)
            {
                Object.DestroyImmediate(created);
            }

            created = null;
        }

        [Test]
        public void TheRosterMenuCreatesARosterWithThePerfectionistAlone()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Personality Roster"));

            created = Selection.activeGameObject;
            var roster = created.GetComponent<PersonalityRoster>();
            Assert.IsNotNull(roster);

            SerializedProperty start = new SerializedObject(roster).FindProperty("unlockedAtStart");
            Assert.AreEqual(1, start.arraySize);
            Assert.IsNotNull(start.GetArrayElementAtIndex(0).objectReferenceValue);
        }

        [Test]
        public void TheUnlockPointMenuCreatesATriggerWithAMarkerAndNoCollisionOnTheMarker()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Personality Unlock Point"));

            created = Selection.activeGameObject;
            var point = created.GetComponent<PersonalityUnlockPoint>();
            Assert.IsNotNull(point);
            Assert.IsTrue(created.GetComponent<Collider>().isTrigger);

            var marker = new SerializedObject(point).FindProperty("marker").objectReferenceValue as Transform;
            Assert.IsNotNull(marker);
            Assert.IsNull(marker.GetComponent<Collider>());
            Assert.AreEqual(0f, created.transform.position.z, 1e-4f);
        }

        [Test]
        public void TheControlHintMenuCreatesAZoneWithALabelAndAStyle()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Control Hint Zone"));

            created = Selection.activeGameObject;
            var zone = created.GetComponent<ControlHintZone>();
            Assert.IsNotNull(zone);
            Assert.IsTrue(created.GetComponent<Collider>().isTrigger);
            Assert.IsNotNull(zone.Label);
            Assert.AreSame(created.transform, zone.Label.transform.parent);

            var style = new SerializedObject(zone).FindProperty("style").objectReferenceValue as ControlHintStyle;
            Assert.IsNotNull(style);
            Assert.IsNotNull(style.font);
        }

        [Test]
        public void TheRosterInspectorWarnsAboutAnEmptyListAndAGap()
        {
            created = new GameObject("Roster", typeof(PersonalityRoster));
            var roster = created.GetComponent<PersonalityRoster>();

            Assert.AreEqual(1, CreateWarnings(roster).Count);
            StringAssert.Contains("No personality", CreateWarnings(roster)[0].text);

            var serialized = new SerializedObject(roster);
            serialized.FindProperty("unlockedAtStart").arraySize = 1;
            serialized.ApplyModifiedProperties();

            StringAssert.Contains("empty", CreateWarnings(roster)[0].text);
        }

        [Test]
        public void TheUnlockPointAndTheHintInspectorsWarnAboutEveryMissingReference()
        {
            created = new GameObject("Point", typeof(BoxCollider), typeof(PersonalityUnlockPoint), typeof(ControlHintZone));

            Assert.AreEqual(2, CreateWarnings(created.GetComponent<PersonalityUnlockPoint>()).Count);
            Assert.AreEqual(3, CreateWarnings(created.GetComponent<ControlHintZone>()).Count);
        }

        [Test]
        public void TheRefusedSwitchReactionInspectorWarnsAboutEveryMissingReference()
        {
            created = new GameObject("Reaction", typeof(SwitchRefusedReaction));

            Assert.AreEqual(2, CreateWarnings(created.GetComponent<SwitchRefusedReaction>()).Count);
        }

        private static System.Collections.Generic.List<HelpBox> CreateWarnings(Component target)
        {
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(target);
            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();
            Object.DestroyImmediate(editor);
            return warnings;
        }
    }
}
