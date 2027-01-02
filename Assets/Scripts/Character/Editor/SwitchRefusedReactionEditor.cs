using UnityEditor;

namespace ProjectSplit.Character.Editor
{
    // Inspector for SwitchRefusedReaction with warnings for the missing body and visual.
    [CustomEditor(typeof(SwitchRefusedReaction))]
    public class SwitchRefusedReactionEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("body", "Assign the Personality Body component. The reaction is disabled without it."),
            ("visual", "Assign the visible capsule. The reaction is disabled without it.")
        };
    }
}
