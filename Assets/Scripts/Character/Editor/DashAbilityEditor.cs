using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for DashAbility: the default fields, the distance of one dash and warnings for odd values.
    [CustomEditor(typeof(DashAbility))]
    public class DashAbilityEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var summary = new Label();
            var warnings = new VisualElement();
            root.Add(summary);
            root.Add(warnings);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            Refresh(summary, warnings);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh(summary, warnings));
            return root;
        }

        private void Refresh(Label summary, VisualElement warnings)
        {
            float speed = serializedObject.FindProperty(nameof(DashAbility.speed)).floatValue;
            float duration = serializedObject.FindProperty(nameof(DashAbility.duration)).floatValue;
            float cooldown = serializedObject.FindProperty(nameof(DashAbility.cooldown)).floatValue;
            float onGround = serializedObject.FindProperty(nameof(DashAbility.exitDecelerationOnGround)).floatValue;
            float inAir = serializedObject.FindProperty(nameof(DashAbility.exitDecelerationInAir)).floatValue;

            summary.text = "Distance of one dash: " + (speed * duration).ToString("F2") + " units";
            warnings.Clear();

            if (speed <= 0f)
            {
                warnings.Add(new HelpBox("The speed is 0: the dash does not move the character.", HelpBoxMessageType.Warning));
            }

            if (cooldown < duration)
            {
                warnings.Add(new HelpBox("The cooldown is shorter than the dash: a new dash can start before the first one ends.", HelpBoxMessageType.Warning));
            }

            if (onGround <= 0f || inAir <= 0f)
            {
                warnings.Add(new HelpBox("A deceleration of 0 keeps the dash speed forever after the dash.", HelpBoxMessageType.Warning));
            }
        }
    }
}
