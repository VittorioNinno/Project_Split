using UnityEngine;

namespace ProjectSplit.Character
{
    // A ring that grows from the character to a given radius, drawn with a line renderer in the X/Y plane.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    [AddComponentMenu("Project Split/Character/Stabilize Wave")]
    public class StabilizeWave : MonoBehaviour
    {
        private const int Segments = 64;

        [Header("Look")]
        [Tooltip("Thickness of the ring, in units.")]
        [Min(0.01f)]
        [SerializeField] private float width = 0.12f;

        [Tooltip("Color of the ring at the start. It fades out while the ring grows.")]
        [SerializeField] private Color color = new Color(0.4f, 0.8f, 1f, 0.9f);

        private LineRenderer line;
        private float radius;
        private float duration;
        private float elapsed;

        // True while the ring is growing.
        public bool IsPlaying { get; private set; }

        // The radius the ring has now, in units.
        public float CurrentRadius { get; private set; }

        // Starts a ring that grows to the given radius in the given time.
        public void Play(float targetRadius, float growDuration)
        {
            radius = targetRadius;
            duration = Mathf.Max(growDuration, 0.01f);
            elapsed = 0f;
            IsPlaying = true;
            line.enabled = true;
            Draw();
        }

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.positionCount = Segments;
            line.alignment = LineAlignment.View;
            line.enabled = false;
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            elapsed += Time.deltaTime;
            Draw();

            if (elapsed >= duration)
            {
                IsPlaying = false;
                line.enabled = false;
            }
        }

        // The ring grows fast at the start and slows down towards its full radius.
        private void Draw()
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            CurrentRadius = radius * (1f - (1f - progress) * (1f - progress));

            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * CurrentRadius);
            }

            Color faded = color;
            faded.a *= 1f - progress;
            line.startColor = faded;
            line.endColor = faded;
            line.startWidth = width;
            line.endWidth = width;
        }

        private void Reset()
        {
            GetComponent<LineRenderer>().enabled = false;
        }
    }
}
