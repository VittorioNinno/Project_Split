using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for FragmentedStructure: warnings, the default fields and the buttons for the scatter and the preview.
    [CustomEditor(typeof(FragmentedStructure))]
    public class FragmentedStructureEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var warnings = new VisualElement();
            root.Add(warnings);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);

            var generate = new Button(Generate) { text = "Generate scatter" };
            generate.tooltip = "Stores the pieces where they are now as the whole structure, and scatters them from the seed.";
            root.Add(generate);

            var preview = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            preview.Add(new Button(() => Show(false)) { text = "Show whole", style = { flexGrow = 1 } });
            preview.Add(new Button(() => Show(true)) { text = "Show scattered", style = { flexGrow = 1 } });
            root.Add(preview);

            Refresh(warnings, generate);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh(warnings, generate));
            return root;
        }

        private void Generate()
        {
            FragmentedStructureTools.GenerateScatter((FragmentedStructure)target);
        }

        private void Show(bool scattered)
        {
            FragmentedStructureTools.Preview((FragmentedStructure)target, scattered);
        }

        private void Refresh(VisualElement warnings, Button generate)
        {
            warnings.Clear();
            var structure = (FragmentedStructure)target;

            foreach (string message in FragmentedStructureTools.GetWarnings(structure))
            {
                warnings.Add(new HelpBox(message, HelpBoxMessageType.Warning));
            }

            bool scattered = structure.PreviewScattered;
            generate.SetEnabled(!scattered);
            if (scattered)
            {
                warnings.Add(new HelpBox("The pieces are shown scattered. Show them whole before generating the scatter.", HelpBoxMessageType.Info));
            }
        }
    }
}
