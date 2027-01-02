using UnityEngine;

namespace ProjectSplit.Character
{
    // Shows the name of a key while the character is in the zone. It disappears when the action is used
    // the required number of times, and it is never shown again. Leaving the zone without using the action only hides it until the character returns.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [AddComponentMenu("Project Split/Level/Control Hint Zone")]
    public class ControlHintZone : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Input of the character that sees the hint. It gives the key names and tells when the action is used.")]
        [SerializeField] private CharacterInput input;

        [Tooltip("Text in the world that shows the key name.")]
        [SerializeField] private TextMesh label;

        [Tooltip("Font, size and color of the text.")]
        [SerializeField] private ControlHintStyle style;

        [Header("Hint")]
        [Tooltip("Name of the input action whose key is shown, for example Jump or Ability.")]
        [SerializeField] private string actionName = "Jump";

        [Tooltip("Times the action must be used while the hint shows before it disappears. Use 2 for a double jump.")]
        [Min(1)]
        [SerializeField] private int requiredPresses = 1;

        private bool inside;
        private int presses;

        public string ActionName => actionName;

        // True while the hint is visible.
        public bool IsShowing { get; private set; }

        // True once the action was used.
        public bool IsDone { get; private set; }

        public TextMesh Label => label;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            if (input == null || label == null || style == null)
            {
                Debug.LogError("ControlHintZone needs an input, a label and a style. The component was disabled.", this);
                enabled = false;
                return;
            }

            ApplyStyle();
            label.gameObject.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsDone && other.GetComponentInParent<CharacterInput>() == input)
            {
                inside = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<CharacterInput>() != input)
            {
                return;
            }

            inside = false;
            if (IsShowing)
            {
                IsShowing = false;
                presses = 0;
                label.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (IsDone)
            {
                return;
            }

            if (IsShowing && input.WasPerformedThisFrame(actionName) && ++presses >= requiredPresses)
            {
                Finish();
            }
            else if (inside && !IsShowing)
            {
                IsShowing = true;
                label.gameObject.SetActive(true);
            }

            if (IsShowing)
            {
                string key = input.GetBindingLabel(actionName);
                label.text = requiredPresses > 1 ? key + " x" + requiredPresses : key;
            }
        }

        private void Finish()
        {
            IsShowing = false;
            IsDone = true;
            label.gameObject.SetActive(false);
        }

        private void ApplyStyle()
        {
            label.font = style.font;
            label.fontSize = style.fontSize;
            label.characterSize = style.characterSize;
            label.color = style.color;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;

            var labelRenderer = label.GetComponent<MeshRenderer>();
            if (labelRenderer != null && style.font != null)
            {
                labelRenderer.sharedMaterial = style.font.material;
            }
        }
    }
}
