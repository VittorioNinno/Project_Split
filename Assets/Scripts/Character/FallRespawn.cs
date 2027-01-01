using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Sends the character back to its starting position after falling below a height or being squeezed by a platform.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor))]
    [AddComponentMenu("Project Split/Character/Fall Respawn")]
    public class FallRespawn : MonoBehaviour
    {
        [Tooltip("Height below which the character goes back to where it started.")]
        [SerializeField] private float minHeight = -15f;

        private CharacterMotor motor;
        private Vector3 startPosition;

        // Raised after the character was sent back to its starting position.
        public event Action Respawned;

        // Sets the position where the character appears after the next fall.
        public void SetRespawnPosition(Vector3 position)
        {
            startPosition = position;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            startPosition = transform.position;
        }

        private void OnEnable()
        {
            motor.Squeezed += Respawn;
        }

        private void OnDisable()
        {
            motor.Squeezed -= Respawn;
        }

        private void FixedUpdate()
        {
            if (motor.isActiveAndEnabled && transform.position.y < minHeight)
            {
                Respawn();
            }
        }

        private void Respawn()
        {
            motor.Teleport(startPosition);
            Respawned?.Invoke();
        }
    }
}
