using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Finds the control hint style asset, or creates it with the built-in font.
    public static class ControlHintAssets
    {
        private const string Folder = "Assets/Data/Hints";
        private const string StylePath = Folder + "/ControlHintStyle.asset";

        public static ControlHintStyle FindOrCreateStyle()
        {
            string[] guids = AssetDatabase.FindAssets("t:ControlHintStyle");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<ControlHintStyle>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Data", "Hints");
            }

            var style = ScriptableObject.CreateInstance<ControlHintStyle>();
            style.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            AssetDatabase.CreateAsset(style, StylePath);
            AssetDatabase.SaveAssets();
            return style;
        }
    }
}
