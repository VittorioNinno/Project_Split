using UnityEngine;

namespace ProjectSplit.CameraRig.Editor.Tests
{
    // Drives a solver with a scripted subject, one frame at a time, the way the game does.
    public class CameraSimulation
    {
        public const float FrameTime = 1f / 60f;
        public const float FieldOfView = 40f;
        public const float WideAspect = 16f / 9f;

        private readonly SideCameraProfile profile;

        private readonly bool ownsProfile;

        public CameraSimulation(float aspect = WideAspect, float bodyHeight = 2f, SideCameraProfile sharedProfile = null)
        {
            ownsProfile = sharedProfile == null;
            profile = ownsProfile ? ScriptableObject.CreateInstance<SideCameraProfile>() : sharedProfile;
            Solver = new SideCameraSolver(profile);
            Aspect = aspect;
            BodyHeight = bodyHeight;
            Zone = profile.DefaultZone;
        }

        public SideCameraProfile Profile => profile;
        public SideCameraSolver Solver { get; }
        public float Aspect { get; }
        public float BodyHeight { get; set; }
        public ZoneSettings Zone { get; set; }
        public Vector3 Feet { get; set; }
        public Vector2 Velocity { get; set; }
        public bool Grounded { get; set; } = true;

        public float VisibleHeight => 2f * Solver.Distance * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
        public float VisibleHalfWidth => VisibleHeight * Aspect * 0.5f;

        public SubjectState State => new SubjectState(Feet, new Vector2(1f, BodyHeight), Velocity, Grounded);

        public void Destroy()
        {
            if (ownsProfile)
            {
                Object.DestroyImmediate(profile);
            }
        }

        public void Snap()
        {
            Solver.Snap(State, Zone, FieldOfView);
        }

        // Runs for a duration. The step callback moves the subject before each frame.
        public void Run(float seconds, System.Action<float> step = null)
        {
            int frames = Mathf.RoundToInt(seconds / FrameTime);
            for (int i = 0; i < frames; i++)
            {
                step?.Invoke(i * FrameTime);
                Solver.Update(State, Zone, FieldOfView, Aspect, FrameTime);
            }
        }

        // Moves the subject along X at a speed for a duration.
        public void RunAlong(float speed, float seconds)
        {
            Velocity = new Vector2(speed, 0f);
            Run(seconds, _ => Feet += new Vector3(speed * FrameTime, 0f, 0f));
        }

        public bool IsInView(Vector2 point, float margin = 0f)
        {
            return Mathf.Abs(point.x - Solver.Center.x) <= VisibleHalfWidth - margin
                && Mathf.Abs(point.y - Solver.Center.y) <= VisibleHeight * 0.5f - margin;
        }

        // True when the whole body is inside the view.
        public bool IsBodyInView()
        {
            SubjectState state = State;
            float halfWidth = state.Size.x * 0.5f;
            return IsInView(new Vector2(state.Center.x - halfWidth, state.FeetPosition.y))
                && IsInView(new Vector2(state.Center.x + halfWidth, state.FeetPosition.y + state.Size.y));
        }
    }
}
