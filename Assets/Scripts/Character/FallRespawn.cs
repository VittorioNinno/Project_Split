using UnityEngine;

namespace ProjectSplit.Character
{
    // Sends the character back to its starting position after falling below a height.
    [RequireComponent(typeof(CharacterMotor))]
    public class FallRespawn : MonoBehaviour
    {
        [SerializeField] private float minHeight = -15f;

        private CharacterMotor motor;
        private Vector3 startPosition;

        private void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            startPosition = transform.position;
        }

        private void FixedUpdate()
        {
            if (transform.position.y < minHeight)
            {
                motor.Teleport(startPosition);
            }
        }
    }
}
