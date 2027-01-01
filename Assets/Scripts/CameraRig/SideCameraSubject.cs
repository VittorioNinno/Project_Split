using System;
using UnityEngine;
using ProjectSplit.Character;

namespace ProjectSplit.CameraRig
{
    // Gives the camera the state of one character. The camera reads its target only here, so a group of
    // characters can take the place of this component later without changing the camera.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor), typeof(CapsuleCollider))]
    [AddComponentMenu("Project Split/Camera/Side Camera Subject")]
    public class SideCameraSubject : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Motor that gives the speed and the ground contact.")]
        [SerializeField] private CharacterMotor motor;

        [Tooltip("Optional. When the character respawns the camera moves to it at once.")]
        [SerializeField] private FallRespawn respawn;

        private CapsuleCollider capsule;

        // Raised when the character was moved to another place, so the camera must not travel there.
        public event Action Warped;

        public SubjectState State
        {
            get
            {
                if (capsule == null)
                {
                    capsule = GetComponent<CapsuleCollider>();
                }

                Vector3 scale = transform.lossyScale;
                Vector2 size = new Vector2(capsule.radius * 2f * Mathf.Abs(scale.x), capsule.height * Mathf.Abs(scale.y));
                Vector3 middle = transform.TransformPoint(capsule.center);
                var feet = new Vector3(middle.x, middle.y - size.y * 0.5f, middle.z);

                Vector2 velocity = motor.Velocity;
                if (motor.Platform != null)
                {
                    velocity += motor.Platform.Velocity;
                }

                return new SubjectState(feet, size, velocity, motor.IsGrounded);
            }
        }

        private void Reset()
        {
            motor = GetComponent<CharacterMotor>();
            respawn = GetComponent<FallRespawn>();
        }

        private void Awake()
        {
            capsule = GetComponent<CapsuleCollider>();

            if (motor == null)
            {
                Debug.LogError("SideCameraSubject needs a character motor. The component was disabled.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (respawn != null)
            {
                respawn.Respawned += OnRespawned;
            }
        }

        private void OnDisable()
        {
            if (respawn != null)
            {
                respawn.Respawned -= OnRespawned;
            }
        }

        private void OnRespawned()
        {
            Warped?.Invoke();
        }
    }
}
