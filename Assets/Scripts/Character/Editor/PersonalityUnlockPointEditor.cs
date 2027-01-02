using UnityEditor;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityUnlockPoint with an error box for each missing reference.
    [CustomEditor(typeof(PersonalityUnlockPoint))]
    public class PersonalityUnlockPointEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("roster", "Assign the Personality Roster. The point is disabled without it."),
            ("personality", "Assign the personality to unlock. The point is disabled without it.")
        };
    }
}
