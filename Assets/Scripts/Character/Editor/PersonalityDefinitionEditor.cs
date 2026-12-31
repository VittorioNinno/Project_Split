using UnityEditor;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for PersonalityDefinition: groups of fields and a warning when the movement is missing.
    [CustomEditor(typeof(PersonalityDefinition))]
    public class PersonalityDefinitionEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("movementParams", "Assign a Movement Params asset. A body cannot use this personality without it.")
        };
    }
}
