using UnityEngine;

namespace ProjectSplit.Character
{
    // A trail behind a moving platform while it is too fast to stand on. It shows in cold colors that the
    // platform cannot be boarded, and it fades away as soon as the platform slows down.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Fast Platform Trail")]
    public class FastPlatformTrail : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The platform to watch. The trail shows while the platform is above its grip speed.")]
        [SerializeField] private MovingPlatform platform;

        [Tooltip("The trail renderer that draws the trail. It should sit on a child of the platform.")]
        [SerializeField] private TrailRenderer trail;

        [Header("Look")]
        [Tooltip("Color of the trail where it starts. Keep it cold: blue, cyan or white.")]
        [SerializeField] private Color color = new Color(0.55f, 0.85f, 1f, 0.9f);

        [Tooltip("Seconds the trail stays visible.")]
        [Min(0.01f)]
        [SerializeField] private float duration = 0.3f;

        [Tooltip("Width of the trail at its start, in units.")]
        [Min(0.01f)]
        [SerializeField] private float width = 0.45f;

        public MovingPlatform Platform => platform;
        public TrailRenderer Trail => trail;
        public Color Color => color;

        // True while the trail is drawn.
        public bool IsShowing => trail != null && trail.emitting;

        private void Awake()
        {
            if (platform == null || trail == null)
            {
                Debug.LogError("FastPlatformTrail needs a platform and a trail renderer. The component was disabled.", this);
                enabled = false;
                return;
            }

            ApplyLook();
            trail.emitting = false;
        }

        private void Update()
        {
            bool show = platform.IsTooFast;
            if (trail.emitting && !show)
            {
                trail.emitting = false;
            }
            else if (!trail.emitting && show)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }

        private void ApplyLook()
        {
            trail.time = duration;
            trail.widthMultiplier = width;
            trail.alignment = LineAlignment.View;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(new Color(color.r * 0.5f, color.g * 0.6f, color.b), 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
        }
    }
}
