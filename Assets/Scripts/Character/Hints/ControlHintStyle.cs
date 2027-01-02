using UnityEngine;

namespace ProjectSplit.Character
{
    // How the control hints look: the font, the size and the color of the key name.
    [CreateAssetMenu(fileName = "ControlHintStyle", menuName = "Project Split/Control Hint Style")]
    public class ControlHintStyle : ScriptableObject
    {
        [Tooltip("Font of the key name.")]
        public Font font;

        [Tooltip("Size of the text in the font, in points.")]
        [Min(1)]
        public int fontSize = 64;

        [Tooltip("Size of a character in world units, multiplied by the font size.")]
        [Min(0.001f)]
        public float characterSize = 0.05f;

        [Tooltip("Color of the text. A cold tint keeps it apart from what can be broken.")]
        public Color color = new Color(0.8f, 0.92f, 1f);
    }
}
