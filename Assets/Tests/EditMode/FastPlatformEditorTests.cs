using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor.Tests
{
    // The Inspector, the Scene view and the menu of the fast platforms.
    public class FastPlatformEditorTests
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
        public void StoppingIsOffByDefaultAndTheGripSpeedLeavesTheSlowPlatformsAlone()
        {
            created = new GameObject("Platform", typeof(BoxCollider), typeof(MovingPlatform));
            var platform = created.GetComponent<MovingPlatform>();

            Assert.IsFalse(platform.IsStoppable);
            Assert.IsFalse(platform.AcceptsStabilize);
            Assert.Greater(platform.GripSpeed, platform.Speed, "A platform with the default speed is always ground.");
        }

        [Test]
        public void TheInspectorWarnsAboutAFastPlatformThatCannotBeStoppedHasAPauseOrNoTrail()
        {
            created = new GameObject("Platform", typeof(BoxCollider), typeof(MovingPlatform));
            var platform = created.GetComponent<MovingPlatform>();
            var serialized = new SerializedObject(platform);
            serialized.FindProperty("speed").floatValue = 14f;
            serialized.FindProperty("gripSpeed").floatValue = 6f;
            serialized.FindProperty("pauseAtPoints").floatValue = 1f;
            serialized.ApplyModifiedProperties();

            var warnings = CreateWarnings(platform);

            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("cannot be stopped")));
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("pauses")));
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("Trail")));
        }

        [Test]
        public void TheInspectorWarnsAboutAStoppablePlatformWithoutALookOrThatIsNeverFast()
        {
            created = new GameObject("Platform", typeof(BoxCollider), typeof(MovingPlatform));
            var platform = created.GetComponent<MovingPlatform>();
            var serialized = new SerializedObject(platform);
            serialized.FindProperty("stoppable").boolValue = true;
            serialized.ApplyModifiedProperties();

            var warnings = CreateWarnings(platform);

            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("look is missing")));
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("always be boarded")));
        }

        [Test]
        public void TheSceneViewLabelTellsTheSpeedTheGripAndTheBrakeDistance()
        {
            created = new GameObject("Platform", typeof(BoxCollider), typeof(MovingPlatform));
            var platform = created.GetComponent<MovingPlatform>();
            var serialized = new SerializedObject(platform);
            serialized.FindProperty("speed").floatValue = 14f;
            serialized.FindProperty("gripSpeed").floatValue = 6f;
            serialized.FindProperty("stoppable").boolValue = true;
            serialized.FindProperty("stability.settleDuration").floatValue = 0.2f;
            serialized.ApplyModifiedProperties();

            MethodInfo describe = typeof(MovingPlatformGizmos).GetMethod("Describe", BindingFlags.NonPublic | BindingFlags.Static);
            var label = (string)describe.Invoke(null, new object[] { platform });

            StringAssert.Contains(14f.ToString("F1") + " u/s", label);
            StringAssert.Contains("not ground above " + 6f.ToString("F1"), label);
            StringAssert.Contains("stops in " + 1.4f.ToString("F1"), label);
        }

        [Test]
        public void TheMenuCreatesAFastPlatformWithALookATrailAndTheAgreedValues()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Fast Moving Platform"));

            created = Selection.activeGameObject;
            var platform = created.GetComponent<MovingPlatform>();
            Assert.IsNotNull(platform);
            Assert.IsTrue(platform.IsStoppable);
            Assert.AreEqual(14f, platform.Speed, 1e-4f);
            Assert.AreEqual(0f, platform.PauseAtPoints, 1e-4f);
            Assert.Less(platform.GripSpeed, platform.Speed);
            Assert.AreEqual(3f, platform.Stability.ownDuration, 1e-4f);
            Assert.AreEqual(0.8f, platform.Stability.destabilizeDuration, 1e-4f);
            Assert.IsNotNull(platform.Visual);
            Assert.IsNull(platform.Visual.GetComponent<Collider>());
            Assert.IsTrue(created.GetComponent<Rigidbody>().isKinematic);

            var trail = created.GetComponent<FastPlatformTrail>();
            Assert.IsNotNull(trail);
            Assert.AreSame(platform, trail.Platform);
            Assert.IsNotNull(trail.Trail);
            Assert.IsNotNull(trail.Trail.sharedMaterial);

            Assert.AreEqual(0, CreateWarnings(platform).FindAll(warning => !warning.text.Contains("path has no points")).Count, "The new platform has no warning but the empty path.");
        }

        [Test]
        public void TheTrailInspectorWarnsAboutEveryMissingReference()
        {
            created = new GameObject("Trail", typeof(FastPlatformTrail));
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(created.GetComponent<FastPlatformTrail>());

            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();

            Assert.AreEqual(2, warnings.Count);
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("platform is missing")));
            Assert.IsTrue(warnings.Exists(warning => warning.text.Contains("trail renderer is missing")));
            Object.DestroyImmediate(editor);
        }

        [Test]
        public void TheTrailAndTheLookUseColdColorsAndNeverOrange()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("GameObject/Project Split/Fast Moving Platform"));
            created = Selection.activeGameObject;
            var serialized = new SerializedObject(created.GetComponent<MovingPlatform>());

            foreach (string field in new[] { "unstableColor", "stableColor", "warningColor" })
            {
                AssertCold(serialized.FindProperty("look." + field).colorValue, field);
            }

            AssertCold(created.GetComponent<FastPlatformTrail>().Color, "trail");
        }

        private static void AssertCold(Color color, string label)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out _);
            Assert.GreaterOrEqual(color.b, color.r, label);
            Assert.IsTrue(hue >= 0.45f && hue <= 0.75f || saturation < 0.15f, label + " is cyan, blue or white.");
        }

        private static System.Collections.Generic.List<HelpBox> CreateWarnings(MovingPlatform platform)
        {
            UnityEditor.Editor editor = UnityEditor.Editor.CreateEditor(platform);
            var warnings = editor.CreateInspectorGUI().Query<HelpBox>().ToList();
            Object.DestroyImmediate(editor);
            return warnings;
        }
    }
}
