using UnityEditor;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityAppearance with warnings for the missing body and renderer.
    [CustomEditor(typeof(PersonalityAppearance))]
    public class PersonalityAppearanceEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("body", "Assign the Personality Body component. The appearance is disabled without it."),
            ("visual", "Assign the renderer of the visible capsule. The appearance is disabled without it.")
        };
    }
}
