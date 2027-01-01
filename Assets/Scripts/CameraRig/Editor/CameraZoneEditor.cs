using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.CameraRig.Editor
{
    // Inspector and Scene view handles of a camera zone. It warns when no camera uses the zone.
    [CustomEditor(typeof(CameraZone))]
    public class CameraZoneEditor : UnityEditor.Editor
    {
        private readonly BoxBoundsHandle areaHandle = new BoxBoundsHandle
        {
            axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Y
        };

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
            var zone = (CameraZone)target;

            if (CameraMenu.IsRegistered(zone))
            {
                return;
            }

            warnings.Add(new HelpBox("No Side Camera Body lists this zone, so it has no effect.", HelpBoxMessageType.Warning));
            warnings.Add(new Button(() => Register(zone, warnings)) { text = "Add to the camera of the scene" });
        }

        private void Register(CameraZone zone, VisualElement warnings)
        {
            CameraMenu.Register(zone);
            Refresh(warnings);
        }

        private void OnSceneGUI()
        {
            var zone = (CameraZone)target;
            Rect area = zone.Area;

            areaHandle.center = area.center;
            areaHandle.size = area.size;

            EditorGUI.BeginChangeCheck();
            areaHandle.DrawHandle();
            if (!EditorGUI.EndChangeCheck())
            {
                return;
            }

            var changed = new SerializedObject(zone);
            changed.FindProperty("center").vector2Value = (Vector2)areaHandle.center - (Vector2)zone.transform.position;
            changed.FindProperty("size").vector2Value = Vector2.Max(areaHandle.size, Vector2.one);
            changed.ApplyModifiedProperties();
        }
    }
}
