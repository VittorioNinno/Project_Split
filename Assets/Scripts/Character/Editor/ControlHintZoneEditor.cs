using UnityEditor;

namespace ProjectSplit.Character.Editor
{
    // Inspector for ControlHintZone with an error box for each missing reference.
    [CustomEditor(typeof(ControlHintZone))]
    public class ControlHintZoneEditor : ReferenceCheckEditor
    {
        protected override (string fieldName, string message)[] RequiredReferences => new[]
        {
            ("input", "Assign the Character Input of the player. The hint is disabled without it."),
            ("label", "Assign the Text Mesh that shows the key. The hint is disabled without it."),
            ("style", "Assign a Control Hint Style. The hint is disabled without it.")
        };
    }
}
