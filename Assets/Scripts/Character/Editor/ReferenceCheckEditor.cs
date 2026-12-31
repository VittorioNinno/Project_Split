using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Default inspector with an error box for each required reference that is not assigned.
    public abstract class ReferenceCheckEditor : UnityEditor.Editor
    {
        // Pairs of field name and message, shown while the field is empty.
        protected abstract (string fieldName, string message)[] RequiredReferences { get; }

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

        // Lets a subclass add its own warnings after the reference checks.
        protected virtual void AddExtraWarnings(VisualElement warnings)
        {
        }

        private void Refresh(VisualElement warnings)
        {
            warnings.Clear();

            foreach ((string fieldName, string message) in RequiredReferences)
            {
                if (serializedObject.FindProperty(fieldName).objectReferenceValue == null)
                {
                    warnings.Add(new HelpBox(message, HelpBoxMessageType.Error));
                }
            }

            AddExtraWarnings(warnings);
        }
    }
}
