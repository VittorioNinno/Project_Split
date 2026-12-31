using UnityEngine;

namespace ProjectSplit.Character
{
    // Kinematic character controller locked to the X/Y plane.
    // It owns the velocity and coordinates the run, jump and collision parts in FixedUpdate.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    [AddComponentMenu("Project Split/Character/Character Motor")]
    public class CharacterMotor : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Provides the horizontal axis and the jump button.")]
        [SerializeField] private CharacterInput input;

        [Tooltip("Movement values of the current personality. It can be swapped at runtime.")]
        [SerializeField] private MovementParams parameters;

        [Header("Collision")]
        [Tooltip("Layers the character collides with.")]
        [SerializeField] private LayerMask collisionMask = ~0;

        private readonly JumpController jump = new JumpController();

        private Rigidbody body;
        private CapsuleCaster caster;
        private CollisionMover mover;
        private float lockedZ;
        private Vector2 velocity;
        private bool grounded;
        private Vector2 groundNormal = Vector2.up;

        public Vector2 Velocity => velocity;
        public bool IsGrounded => grounded;

        // Layers the character collides with.
        public LayerMask CollisionMask => collisionMask;

        // Movement values in use.
        public MovementParams Parameters => parameters;

        // Swaps the parameter set, for example when the active personality changes.
        // While rising, the vertical speed is rescaled so the height still left to climb stays the same,
        // using the gravity that is really acting before and after the swap.
        // Falling and horizontal speed are not changed.
        public void ApplyParameters(MovementParams newParameters)
        {
            if (!grounded && velocity.y > 0f)
            {
                float height = body.position.y;
                float oldGravity = jump.GetGravity(parameters, velocity.y, input.JumpHeld, height);
                float newGravity = jump.GetGravity(newParameters, velocity.y, input.JumpHeld, height);
                velocity.y *= Mathf.Sqrt(newGravity / oldGravity);
            }

            parameters = newParameters;
        }

        // Places the character at a position and clears all motion.
        public void Teleport(Vector3 position)
        {
            position.z = lockedZ;
            velocity = Vector2.zero;
            grounded = false;
            jump.Reset();
            body.position = position;
            transform.position = position;
        }

        // Moves the character without touching its velocity or its jump state.
        public void Reposition(Vector3 position)
        {
            position.z = lockedZ;
            jump.ShiftReference(position.y - body.position.y);
            body.position = position;
            transform.position = position;
        }

        private void Reset()
        {
            input = GetComponent<CharacterInput>();
        }

        private void Awake()
        {
            if (input == null || parameters == null)
            {
                Debug.LogError("CharacterMotor needs both an input and a movement parameters asset. The component was disabled.", this);
                enabled = false;
                return;
            }

            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            caster = new CapsuleCaster(body, GetComponent<CapsuleCollider>());
            mover = new CollisionMover(caster);
            lockedZ = transform.position.z;
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            caster.CollisionMask = collisionMask;

            Vector3 position = body.position;
            position.z = lockedZ;

            jump.UpdateTimers(parameters, grounded, input.ConsumeJumpPressed(), deltaTime);
            velocity.x = RunController.CalculateSpeed(parameters, velocity.x, input.Move, grounded, deltaTime);

            bool jumped = jump.TryStartJump(parameters, position.y, out float jumpSpeed);
            if (jumped)
            {
                velocity.y = jumpSpeed;
                grounded = false;
            }

            VerticalStep step = jump.CalculateVerticalStep(parameters, velocity.y, grounded, input.JumpHeld, position.y, deltaTime);
            velocity.y = step.Speed;

            if (mover.MoveHorizontally(ref position, velocity.x * deltaTime, grounded, groundNormal, parameters))
            {
                velocity.x = 0f;
            }

            if (mover.MoveVertically(ref position, step.Distance, parameters))
            {
                velocity.y = 0f;
            }

            UpdateGround(ref position, jumped);
            body.MovePosition(position);
        }

        private void UpdateGround(ref Vector3 position, bool jumped)
        {
            bool wasGrounded = grounded;
            grounded = false;

            if (jumped || velocity.y > 0f)
            {
                return;
            }

            if (mover.TryFindGround(ref position, wasGrounded, parameters, out Vector2 normal))
            {
                grounded = true;
                groundNormal = normal;
                velocity.y = 0f;
            }
        }
    }
}
