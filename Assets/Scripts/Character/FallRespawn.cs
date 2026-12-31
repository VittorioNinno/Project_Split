using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Sends the character back to its starting position after falling below a height.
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

        private void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            startPosition = transform.position;
        }

        private void FixedUpdate()
        {
            if (motor.isActiveAndEnabled && transform.position.y < minHeight)
            {
                motor.Teleport(startPosition);
                Respawned?.Invoke();
            }
        }
    }
}
