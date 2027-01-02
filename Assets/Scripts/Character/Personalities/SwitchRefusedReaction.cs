using UnityEngine;

namespace ProjectSplit.Character
{
    // Shakes the visible capsule for a moment when a personality switch is refused for lack of room.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Switch Refused Reaction")]
    public class SwitchRefusedReaction : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Body that refuses the switch.")]
        [SerializeField] private PersonalityBody body;

        [Tooltip("Visible capsule that shakes. It should be a child without a collider.")]
        [SerializeField] private Transform visual;

        [Header("Shake")]
        [Tooltip("Seconds the shake lasts.")]
        [Min(0.05f)]
        [SerializeField] private float duration = 0.3f;

        [Tooltip("Largest sideways offset of the shake, in units.")]
        [Min(0f)]
        [SerializeField] private float amplitude = 0.15f;

        [Tooltip("Number of back and forth movements during the shake.")]
        [Min(1)]
        [SerializeField] private int shakes = 4;

        private Vector3 restPosition;
        private float timeLeft;

        // True while the capsule is shaking.
        public bool IsReacting => timeLeft > 0f;

        private void Awake()
        {
            if (body == null || visual == null)
            {
                Debug.LogError("SwitchRefusedReaction needs a body and a visual. The component was disabled.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            body.Rejected += React;
        }

        private void OnDisable()
        {
            if (body != null)
            {
                body.Rejected -= React;
            }

            if (IsReacting)
            {
                Finish();
            }
        }

        private void React(PersonalityDefinition refused)
        {
            if (!IsReacting)
            {
                restPosition = visual.localPosition;
            }

            timeLeft = duration;
        }

        private void Update()
        {
            if (!IsReacting)
            {
                return;
            }

            timeLeft -= Time.deltaTime;

            if (timeLeft <= 0f)
            {
                Finish();
                return;
            }

            float progress = 1f - timeLeft / duration;
            float offset = Mathf.Sin(progress * shakes * 2f * Mathf.PI) * amplitude * (1f - progress);
            visual.localPosition = restPosition + new Vector3(offset, 0f, 0f);
        }

        private void Finish()
        {
            visual.localPosition = restPosition;
            timeLeft = 0f;
        }
    }
}
