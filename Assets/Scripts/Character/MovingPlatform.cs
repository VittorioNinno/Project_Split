using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // A platform that travels along a path of points, waiting at each of them.
    // It plans its move in FixedUpdate before the characters do, so a character can follow it within the same step.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Moving Platform")]
    public class MovingPlatform : KinematicPlatform
    {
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

        protected override void Awake()
        {
            base.Awake();

            position = Origin;
            BuildWaypoints();
            target = waypoints.Length > 1 ? 1 : 0;
            pauseLeft = pauseAtPoints;
        }

        protected override void Plan(float deltaTime, out Vector2 plannedPosition, out float angle)
        {
            Advance(deltaTime);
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
        private void Advance(float deltaTime)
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
                float reach = speed * timeLeft;

                if (reach < distance)
                {
                    position += toTarget / distance * reach;
                    return;
                }

                position = waypoints[target];
                timeLeft -= distance / speed;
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

        private void OnValidate()
        {
            speed = Mathf.Max(speed, 0.01f);
            pauseAtPoints = Mathf.Max(pauseAtPoints, 0f);
        }
    }
}
