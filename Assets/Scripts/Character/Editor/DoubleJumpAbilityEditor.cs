using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for DoubleJumpAbility with a warning for a jump that is too small to notice.
    [CustomEditor(typeof(DoubleJumpAbility))]
    public class DoubleJumpAbilityEditor : UnityEditor.Editor
    {
        private const float SmallestUsefulHeight = 0.3f;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var warnings = new VisualElement();
            root.Add(warnings);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            Refresh(warnings);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh(warnings));
            return root;
        }

        private void Refresh(VisualElement warnings)
        {
            warnings.Clear();

            if (serializedObject.FindProperty(nameof(DoubleJumpAbility.jumpHeight)).floatValue < SmallestUsefulHeight)
            {
                warnings.Add(new HelpBox("The extra jump is very small. Players will hardly notice it.", HelpBoxMessageType.Warning));
            }
        }
    }
}
