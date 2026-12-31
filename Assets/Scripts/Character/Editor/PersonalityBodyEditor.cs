using UnityEditor;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityBody with a warning for the missing motor.
    [CustomEditor(typeof(PersonalityBody))]
    public class PersonalityBodyEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("motor", "Assign the Character Motor component. The personality body is disabled without it.")
        };
    }
}
