using UnityEngine;

namespace ProjectSplit.Character
{
    // A platform that sways in an irregular but repeatable way. When it is stabilized it settles smoothly at its
    // ordered position and stays still for a while, then it becomes unstable again, slowly. The effect belongs to the
    // platform, so it goes on whatever the character does after triggering it.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Unstable Platform")]
    public class UnstablePlatform : KinematicPlatform, IStabilizable
    {
        private const float NoiseRatio = 2.236f;
        private const float SecondWaveWeight = 0.6f;

        [Header("Sway")]
        [Tooltip("How far the platform moves from its ordered position, in units.")]
        [Min(0f)]
        [SerializeField] private float amplitude = 0.5f;

        [Tooltip("How fast the sway goes. 1 is a slow, calm sway.")]
        [Min(0.01f)]
        [SerializeField] private float speed = 1f;

        [Tooltip("How much the platform tilts at most, in degrees. It never goes beyond the steepest slope a character can walk.")]
        [Range(0f, 45f)]
        [SerializeField] private float tilt = 4f;

        [Tooltip("Decides the shape of the sway. The same seed always gives the same sway.")]
        [SerializeField] private int seed = 1;

        [Tooltip("Gives the steepest slope a character can walk. Without it the platform does not tilt.")]
        [SerializeField] private MovementParams slopeReference;

        [Header("Stability")]
        [SerializeField] private StabilitySettings stability = new StabilitySettings(0.8f, 2f, 1f);

        [Header("Look")]
        [Tooltip("The object with the renderers of the platform. It has no collider, so it can shake without moving the platform.")]
        [SerializeField] private Transform visual;

        [SerializeField] private StabilityLook look = new StabilityLook();

        private readonly float[] phases = new float[6];
        private StabilityCycle cycle;
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 visualStart;
        private float time;

        public StabilityState State => cycle.State;

        // Seconds left of the stable time. It is 0 while the platform is not stable.
        public float StableTimeLeft => cycle.StableTimeLeft;

        // True in the last seconds of the stable time.
        public bool IsWarning => cycle.IsWarning;

        // How strong the sway is, from 0 (ordered position) to 1 (full sway).
        public float Instability => cycle.Instability;

        // The tilt used: the set value, limited to the steepest slope a character can walk.
        public float MaxTilt => Mathf.Min(tilt, WalkableSlope);

        // The steepest slope a character can walk, or 0 when the reference is missing.
        public float WalkableSlope => slopeReference != null ? slopeReference.maxSlopeAngle : 0f;

        public float Tilt => tilt;
        public float Amplitude => amplitude;
        public MovementParams SlopeReference => slopeReference;
        public Transform Visual => visual;

        // The times of the cycle. Change them before the platform wakes up.
        public StabilitySettings Stability => stability;

        // Where the platform is ordered to be: in play mode where it started, otherwise where it is.
        public Vector3 OrderedPosition => Application.isPlaying ? Origin : transform.position;

        public bool AcceptsStabilize => true;

        // Stabilizes the platform for the given time, which starts when it reaches its ordered position.
        // Using it on a platform that is already stable starts the time again.
        public void Stabilize(float duration)
        {
            cycle.Stabilize(stability.ResolveDuration(duration));
        }

        protected override void Awake()
        {
            base.Awake();

            cycle = new StabilityCycle(stability);
            AssignPhases();

            if (visual != null)
            {
                renderers = visual.GetComponentsInChildren<Renderer>();
                visualStart = visual.localPosition;
            }

            propertyBlock = new MaterialPropertyBlock();
        }

        // Each sway starts at zero, so the platform does not jump when the scene begins. The seed decides the rest.
        private void AssignPhases()
        {
            var random = new System.Random(seed);
            for (int pair = 0; pair < phases.Length; pair += 2)
            {
                float first = Mathf.Asin((float)(random.NextDouble() * 1.2 - 0.6));
                phases[pair] = random.NextDouble() < 0.5 ? first : Mathf.PI - first;
                phases[pair + 1] = -Mathf.Asin(Mathf.Sin(phases[pair]) / SecondWaveWeight);
            }
        }

        protected override void Plan(float deltaTime, out Vector2 position, out float angle)
        {
            time += deltaTime;
            cycle.Advance(deltaTime);

            float strength = cycle.Instability;
            position = (Vector2)Origin + strength * new Vector2(Sway(0, 1), Sway(2, 3)) * amplitude;
            angle = strength * Sway(4, 5) * MaxTilt;
        }

        // Two waves that never line up, so the sway is irregular. The result is between -1 and 1.
        private float Sway(int first, int second)
        {
            float rate = speed * (first + 2) * 0.35f;
            float wave = Mathf.Sin(time * rate + phases[first]) + SecondWaveWeight * Mathf.Sin(time * rate * NoiseRatio + phases[second]);
            return wave / 1.6f;
        }

        private void Update()
        {
            if (renderers != null)
            {
                StabilityLook.Paint(renderers, propertyBlock, look.GetColor(cycle, Time.time));
            }

            if (visual != null)
            {
                visual.localPosition = visualStart + look.GetShake(cycle, Time.time);
            }
        }

        // The look is at the local position it had when the platform woke up.
        public Vector3 VisualOffset => visual != null ? visual.localPosition - visualStart : Vector3.zero;
    }
}
