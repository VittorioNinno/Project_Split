using UnityEngine;

namespace ProjectSplit.Character
{
    // A platform that sways in an irregular but repeatable way. When it is stabilized it settles smoothly at its
    // ordered position and stays still for a while, then it becomes unstable again, slowly. The effect belongs to the
    // platform, so it goes on whatever the character does after triggering it.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Unstable Platform")]
    public class UnstablePlatform : KinematicPlatform
    {
        private const float NoiseRatio = 2.236f;
        private const float SecondWaveWeight = 0.6f;
        private const float MinimumDuration = 0.01f;
        private const float ShakeSpeed = 53f;

        // Where the platform is in its cycle of instability.
        public enum StabilityState
        {
            // Swaying with its full strength.
            Unstable,

            // Moving to the ordered position. The stable time starts when it gets there.
            Settling,

            // Still at the ordered position.
            Stable,

            // Swaying again, with a strength that grows from zero.
            Destabilizing
        }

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
        [Tooltip("Seconds the platform takes to reach its ordered position after it is stabilized.")]
        [Min(0.01f)]
        [SerializeField] private float settleDuration = 0.8f;

        [Tooltip("Seconds the sway takes to grow back to its full strength when the stable time ends.")]
        [Min(0.01f)]
        [SerializeField] private float destabilizeDuration = 2f;

        [Header("Warning")]
        [Tooltip("Seconds before the end of the stable time in which the platform warns that it is about to end.")]
        [Min(0f)]
        [SerializeField] private float warningTime = 1f;

        [Tooltip("How far the look of the platform shakes, at the end of the warning. It only moves the look, not the collider.")]
        [Min(0f)]
        [SerializeField] private float warningShake = 0.06f;

        [Tooltip("How many times per second the color flashes during the warning.")]
        [Min(0f)]
        [SerializeField] private float warningFlashRate = 6f;

        [Header("Look")]
        [Tooltip("The object with the renderers of the platform. It has no collider, so it can shake without moving the platform.")]
        [SerializeField] private Transform visual;

        [SerializeField] private Color unstableColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] private Color stableColor = new Color(0.3f, 0.85f, 0.4f);
        [SerializeField] private Color warningColor = new Color(1f, 0.2f, 0.2f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly float[] phases = new float[6];
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 visualStart;
        private StabilityState state = StabilityState.Unstable;
        private float instability = 1f;
        private float holdDuration;
        private float holdLeft;
        private float time;

        public StabilityState State => state;

        // Seconds left of the stable time. It is 0 while the platform is not stable.
        public float StableTimeLeft => state == StabilityState.Stable ? holdLeft : 0f;

        // True in the last seconds of the stable time.
        public bool IsWarning => state == StabilityState.Stable && holdLeft <= warningTime;

        // How strong the sway is, from 0 (ordered position) to 1 (full sway).
        public float Instability => Smooth(instability);

        // The tilt used: the set value, limited to the steepest slope a character can walk.
        public float MaxTilt => Mathf.Min(tilt, WalkableSlope);

        // The steepest slope a character can walk, or 0 when the reference is missing.
        public float WalkableSlope => slopeReference != null ? slopeReference.maxSlopeAngle : 0f;

        public float Tilt => tilt;
        public float Amplitude => amplitude;
        public MovementParams SlopeReference => slopeReference;
        public Transform Visual => visual;

        // Where the platform is ordered to be: in play mode where it started, otherwise where it is.
        public Vector3 OrderedPosition => Application.isPlaying ? Origin : transform.position;

        // Stabilizes the platform for the given time, which starts when it reaches its ordered position.
        // Using it on a platform that is already stable starts the time again.
        public void Stabilize(float duration)
        {
            holdDuration = Mathf.Max(duration, 0f);

            if (state == StabilityState.Stable)
            {
                holdLeft = holdDuration;
                return;
            }

            state = StabilityState.Settling;
        }

        protected override void Awake()
        {
            base.Awake();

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
            AdvanceState(deltaTime);

            float strength = Smooth(instability);
            position = (Vector2)Origin + strength * new Vector2(Sway(0, 1), Sway(2, 3)) * amplitude;
            angle = strength * Sway(4, 5) * MaxTilt;
        }

        private void AdvanceState(float deltaTime)
        {
            switch (state)
            {
                case StabilityState.Settling:
                    instability = Mathf.MoveTowards(instability, 0f, deltaTime / Mathf.Max(settleDuration, MinimumDuration));
                    if (instability <= 0f)
                    {
                        state = StabilityState.Stable;
                        holdLeft = holdDuration;
                    }
                    break;

                case StabilityState.Stable:
                    holdLeft -= deltaTime;
                    if (holdLeft <= 0f)
                    {
                        holdLeft = 0f;
                        state = StabilityState.Destabilizing;
                    }
                    break;

                case StabilityState.Destabilizing:
                    instability = Mathf.MoveTowards(instability, 1f, deltaTime / Mathf.Max(destabilizeDuration, MinimumDuration));
                    if (instability >= 1f)
                    {
                        state = StabilityState.Unstable;
                    }
                    break;
            }
        }

        // Two waves that never line up, so the sway is irregular. The result is between -1 and 1.
        private float Sway(int first, int second)
        {
            float rate = speed * (first + 2) * 0.35f;
            float wave = Mathf.Sin(time * rate + phases[first]) + SecondWaveWeight * Mathf.Sin(time * rate * NoiseRatio + phases[second]);
            return wave / 1.6f;
        }

        private static float Smooth(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private void Update()
        {
            ApplyColor();
            ApplyShake();
        }

        private void ApplyColor()
        {
            if (renderers == null)
            {
                return;
            }

            Color color = Color.Lerp(stableColor, unstableColor, Smooth(instability));
            if (IsWarning)
            {
                float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * warningFlashRate * Mathf.PI * 2f);
                color = Color.Lerp(stableColor, warningColor, flash);
            }

            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetColor(ColorId, color);

            foreach (Renderer target in renderers)
            {
                target.SetPropertyBlock(propertyBlock);
            }
        }

        // A shake that only moves the look. It grows during the warning, so it can be told without the colors.
        private void ApplyShake()
        {
            if (visual == null)
            {
                return;
            }

            Vector3 shake = Vector3.zero;
            if (IsWarning && warningTime > 0f)
            {
                float growth = 1f - Mathf.Clamp01(holdLeft / warningTime);
                float t = Time.time * ShakeSpeed;
                shake = new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.3f + 1f), 0f) * (warningShake * growth);
            }

            visual.localPosition = visualStart + shake;
        }

        // The look is at the local position it had when the platform woke up.
        public Vector3 VisualOffset => visual != null ? visual.localPosition - visualStart : Vector3.zero;
    }
}
