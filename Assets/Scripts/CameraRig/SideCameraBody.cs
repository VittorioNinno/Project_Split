using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Cinemachine body that places the side camera. It takes the place of the position composer.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Camera/Side Camera Body")]
    [CameraPipeline(CinemachineCore.Stage.Body)]
    public class SideCameraBody : CinemachineComponentBase
    {
        [Header("References")]
        [Tooltip("The character the camera frames.")]
        [SerializeField] private SideCameraSubject subject;

        [Tooltip("Values that shape the camera.")]
        [SerializeField] private SideCameraProfile profile;

        [Header("Zones")]
        [Tooltip("Zones that change the framing. A zone that is not in this list has no effect.")]
        [SerializeField] private List<CameraZone> zones = new List<CameraZone>();

        private SideCameraSolver solver;
        private bool snapPending = true;

        public SideCameraSubject Subject => subject;
        public SideCameraProfile Profile => profile;
        public IReadOnlyList<CameraZone> Zones => zones;

        // The solver of the camera, or null before the first frame.
        public SideCameraSolver Solver => solver;

        public override bool IsValid => enabled && subject != null && profile != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime() => profile != null ? profile.LongestSmoothTime : 0f;

        // Moves the camera to where it wants to be on the next frame, with no travel.
        public void RequestSnap()
        {
            snapPending = true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            snapPending = true;

            if (subject != null)
            {
                subject.Warped += RequestSnap;
            }
        }

        protected override void OnDisable()
        {
            if (subject != null)
            {
                subject.Warped -= RequestSnap;
            }

            base.OnDisable();
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
            {
                return;
            }

            if (solver == null || solver.Profile != profile)
            {
                solver = new SideCameraSolver(profile);
                snapPending = true;
            }

            SubjectState state = subject.State;
            ZoneSettings zone = ZoneSelector.Select(zones, state.Center, profile.DefaultZone);
            float fieldOfView = curState.Lens.FieldOfView;
            float aspect = curState.Lens.Aspect;

            if (snapPending || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid)
            {
                solver.Snap(state, zone, fieldOfView);
                snapPending = false;
            }
            else
            {
                solver.Update(state, zone, fieldOfView, aspect, deltaTime);
            }

            curState.RawPosition = new Vector3(solver.Center.x, solver.Center.y, state.FeetPosition.z - solver.Distance);
        }
    }
}
