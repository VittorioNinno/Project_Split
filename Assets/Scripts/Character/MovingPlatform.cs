using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // A platform that travels along a path of points, waiting at each of them.
    // It plans its move in FixedUpdate before the characters do, so a character can follow it within the same step.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Moving Platform")]
    public class MovingPlatform : KinematicPlatform, IStabilizable
    {
        private const float StoppedSpeed = 1e-3f;
        private const int MaxPointsPerStep = 16;

        // How the platform goes through its points.
        public enum PathMode
        {
            // Goes to the last point and comes back the same way.
            PingPong,

            // Goes to the last point, then straight back to the start and starts again.
            Loop
        }

        [Header("Path")]
        [Tooltip("Points the platform goes through, relative to its starting position. The starting position is the first point.")]
        [SerializeField] private Vector2[] points = { new Vector2(5f, 0f) };

        [Tooltip("Ping pong comes back along the same path. Loop closes the path from the last point to the start.")]
        [SerializeField] private PathMode mode = PathMode.PingPong;

        [Header("Movement")]
        [Tooltip("Speed along the path, in units per second.")]
        [Min(0.01f)]
        [SerializeField] private float speed = 3f;

        [Tooltip("Seconds the platform waits at each point of the path.")]
        [Min(0f)]
        [SerializeField] private float pauseAtPoints = 1f;

        [Header("Grip")]
        [Tooltip("Speed, in units per second, above which the platform is solid but is not ground (a fast platform uses about 6): it carries no one, gives no speed to a jump and does not restore the abilities.")]
        [Min(0f)]
        [SerializeField] private float gripSpeed = 20f;

        [Header("Stabilize")]
        [Tooltip("When on, the Stabilize ability stops the platform where it is, and it starts again from the same point when the stable time ends.")]
        [SerializeField] private bool stoppable;

        [Tooltip("Seconds to stop, seconds to start again, and the warning before the platform starts again. Set an own duration to replace the time of the ability.")]
        [SerializeField] private StabilitySettings stability = new StabilitySettings(0.15f, 0.8f, 1f);

        [Header("Look")]
        [Tooltip("The object with the renderers of the platform. It has no collider, so it can shake without moving the platform. Only used when the platform can be stopped.")]
        [SerializeField] private Transform visual;

        [SerializeField] private StabilityLook look = new StabilityLook
        {
            unstableColor = new Color(0.25f, 0.5f, 0.95f),
            stableColor = new Color(0.45f, 0.85f, 1f),
            warningColor = new Color(0.9f, 1f, 1f)
        };

        private StabilityCycle cycle;
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 visualStart;
        private Vector2[] waypoints;
        private Vector2 position;
        private int target;
        private int direction = 1;
        private float pauseLeft;

        // Points of the path, relative to the starting position.
        public IReadOnlyList<Vector2> Points => points;

        // Where the path starts: the position the platform had when the scene began.
        public Vector3 PathOrigin => Application.isPlaying ? Origin : transform.position;

        public PathMode Mode => mode;
        public float Speed => speed;
        public float GripSpeed => gripSpeed;
        public bool IsStoppable => stoppable;
        public float PauseAtPoints => pauseAtPoints;
        public Transform Visual => visual;

        // The times of the stop. Change them before the platform wakes up.
        public StabilitySettings Stability => stability;

        public StabilityState State => cycle.State;
        public float StableTimeLeft => cycle.StableTimeLeft;
        public bool IsWarning => cycle.IsWarning;

        // How strong the movement is, from 0 (stopped) to 1 (full speed).
        public float Instability => cycle.Instability;

        // Speed along the path right now, in units per second. It is the speed the platform is asked to have,
        // so it does not dip for a step when the platform turns round at the end of its path.
        public float CurrentSpeed => stoppable ? speed * cycle.Instability : speed;

        // True when the platform is faster than the grip speed, so it is not ground.
        public bool IsTooFast => CurrentSpeed > gripSpeed;

        public override bool CarriesCharacters => !IsTooFast;

        public bool AcceptsStabilize => stoppable;

        // Stops the platform for the given time, which starts when it has stopped.
        // Using it on a platform that is already stopped starts the time again.
        public void Stabilize(float duration)
        {
            if (stoppable)
            {
                cycle.Stabilize(stability.ResolveDuration(duration));
            }
        }

        protected override void Awake()
        {
            base.Awake();

            cycle = new StabilityCycle(stability);
            propertyBlock = new MaterialPropertyBlock();
            if (stoppable && visual != null)
            {
                renderers = visual.GetComponentsInChildren<Renderer>();
                visualStart = visual.localPosition;
            }

            position = Origin;
            BuildWaypoints();
            target = waypoints.Length > 1 ? 1 : 0;
            pauseLeft = pauseAtPoints;
        }

        protected override void Plan(float deltaTime, out Vector2 plannedPosition, out float angle)
        {
            float travelSpeed = speed;
            if (stoppable)
            {
                cycle.Advance(deltaTime);
                travelSpeed *= cycle.Instability;
            }

            Advance(deltaTime, travelSpeed);
            plannedPosition = position;
            angle = 0f;
        }

        private void BuildWaypoints()
        {
            waypoints = new Vector2[points.Length + 1];
            waypoints[0] = Origin;

            for (int i = 0; i < points.Length; i++)
            {
                waypoints[i + 1] = (Vector2)Origin + points[i];
            }
        }

        // Moves along the path for the given time, carrying the time left over from one point to the next.
        private void Advance(float deltaTime, float travelSpeed)
        {
            if (waypoints.Length < 2)
            {
                return;
            }

            float timeLeft = deltaTime;
            for (int i = 0; i < MaxPointsPerStep && timeLeft > 0f; i++)
            {
                if (pauseLeft > 0f)
                {
                    float waited = Mathf.Min(pauseLeft, timeLeft);
                    pauseLeft -= waited;
                    timeLeft -= waited;
                    continue;
                }

                Vector2 toTarget = waypoints[target] - position;
                float distance = toTarget.magnitude;
                if (travelSpeed < StoppedSpeed)
                {
                    return;
                }

                float reach = travelSpeed * timeLeft;

                if (reach < distance)
                {
                    position += toTarget / distance * reach;
                    return;
                }

                position = waypoints[target];
                timeLeft -= distance / travelSpeed;
                pauseLeft = pauseAtPoints;
                ChooseNextTarget();
            }
        }

        private void ChooseNextTarget()
        {
            int last = waypoints.Length - 1;

            if (mode == PathMode.Loop)
            {
                target = target == last ? 0 : target + 1;
                return;
            }

            if (target == last)
            {
                direction = -1;
            }
            else if (target == 0)
            {
                direction = 1;
            }

            target += direction;
        }

        private void Update()
        {
            if (renderers != null)
            {
                StabilityLook.Paint(renderers, propertyBlock, look.GetColor(cycle, Time.time));
            }

            if (stoppable && visual != null)
            {
                visual.localPosition = visualStart + look.GetShake(cycle, Time.time);
            }
        }

        private void OnValidate()
        {
            gripSpeed = Mathf.Max(gripSpeed, 0f);
            speed = Mathf.Max(speed, 0.01f);
            pauseAtPoints = Mathf.Max(pauseAtPoints, 0f);
        }
    }
}
