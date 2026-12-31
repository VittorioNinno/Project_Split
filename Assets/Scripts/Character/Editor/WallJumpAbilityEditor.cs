using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for WallJumpAbility with warnings for values that make the wall jump hard to use.
    [CustomEditor(typeof(WallJumpAbility))]
    public class WallJumpAbilityEditor : UnityEditor.Editor
    {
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

            if (serializedObject.FindProperty(nameof(WallJumpAbility.pushSpeed)).floatValue <= 0f)
            {
                warnings.Add(new HelpBox("The push speed is 0: the character will jump straight up along the wall.", HelpBoxMessageType.Warning));
            }

            if (serializedObject.FindProperty(nameof(WallJumpAbility.slideSpeed)).floatValue <= 0f)
            {
                warnings.Add(new HelpBox("The slide speed is 0: the character will stick to the wall while pressing toward it.", HelpBoxMessageType.Warning));
            }

            if (serializedObject.FindProperty(nameof(WallJumpAbility.controlLockTime)).floatValue > 0.6f)
            {
                warnings.Add(new HelpBox("A long control lock makes the character feel out of control.", HelpBoxMessageType.Warning));
            }
        }
    }
}
