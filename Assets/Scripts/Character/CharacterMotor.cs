using UnityEngine;

namespace ProjectSplit.Character
{
    // Kinematic character controller locked to the X/Y plane.
    // Movement is computed here with capsule casts and applied with MovePosition in FixedUpdate.
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class CharacterMotor : MonoBehaviour
    {
        private const int MaxSlideIterations = 3;
        private const int HitBufferSize = 16;

        [SerializeField] private CharacterInput input;
        [SerializeField] private MovementParams parameters;
        [SerializeField] private LayerMask collisionMask = ~0;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

        private Rigidbody body;
        private CapsuleCollider capsule;
        private float lockedZ;
        private Vector2 velocity;
        private bool grounded;
        private Vector2 groundNormal = Vector2.up;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float jumpStartHeight;

        public Vector2 Velocity => velocity;
        public bool IsGrounded => grounded;

        // Swaps the parameter set, for example when the active personality changes.
        public MovementParams Parameters
        {
            get => parameters;
            set => parameters = value;
        }

        // Places the character at a position and clears all motion.
        public void Teleport(Vector3 position)
        {
            position.z = lockedZ;
            velocity = Vector2.zero;
            grounded = false;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            body.position = position;
            transform.position = position;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();

            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            lockedZ = transform.position.z;
        }

        private void FixedUpdate()
        {
            if (parameters == null || input == null)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;

            UpdateTimers(deltaTime);
            ApplyHorizontalVelocity(deltaTime);
            bool jumped = TryJump();
            float verticalDistance = ApplyVerticalVelocity(deltaTime);

            Vector3 position = body.position;
            position.z = lockedZ;

            MoveHorizontally(ref position, deltaTime);
            MoveVertically(ref position, verticalDistance);
            UpdateGround(ref position, jumped);

            body.MovePosition(position);
        }

        private void UpdateTimers(float deltaTime)
        {
            coyoteTimer = grounded ? parameters.coyoteTime : coyoteTimer - deltaTime;

            if (input.ConsumeJumpPressed())
            {
                jumpBufferTimer = parameters.jumpBufferTime;
            }
            else
            {
                jumpBufferTimer -= deltaTime;
            }
        }

        private void ApplyHorizontalVelocity(float deltaTime)
        {
            float target = input.Move * parameters.maxRunSpeed;
            bool hasInput = Mathf.Abs(input.Move) > 0.01f;

            float rate;
            if (grounded)
            {
                rate = hasInput ? parameters.groundAcceleration : parameters.groundDeceleration;
            }
            else
            {
                rate = hasInput ? parameters.airAcceleration : parameters.airDeceleration;
            }

            velocity.x = Mathf.MoveTowards(velocity.x, target, rate * deltaTime);
        }

        private bool TryJump()
        {
            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                velocity.y = parameters.JumpVelocity;
                jumpStartHeight = body.position.y;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                grounded = false;
                return true;
            }

            return false;
        }

        // Applies gravity and returns the vertical distance to travel this step.
        // The distance uses the average of the old and new speed, which keeps jump heights exact.
        private float ApplyVerticalVelocity(float deltaTime)
        {
            if (grounded && velocity.y <= 0f)
            {
                velocity.y = 0f;
            }

            float gravity = parameters.Gravity;

            if (velocity.y > 0f && !input.JumpHeld)
            {
                // Released early: the jump still reaches the minimum height, then loses speed faster.
                float remaining = parameters.minJumpHeight - (body.position.y - jumpStartHeight);
                if (remaining > 0f)
                {
                    velocity.y = Mathf.Min(velocity.y, Mathf.Sqrt(2f * gravity * remaining));
                }
                else
                {
                    gravity *= parameters.fallGravityMultiplier;
                }
            }
            else if (velocity.y < 0f)
            {
                gravity *= parameters.fallGravityMultiplier;
            }

            float previousSpeed = velocity.y;
            velocity.y = Mathf.Max(velocity.y - gravity * deltaTime, -parameters.maxFallSpeed);

            return (previousSpeed + velocity.y) * 0.5f * deltaTime;
        }

        private void MoveHorizontally(ref Vector3 position, float deltaTime)
        {
            float distance = velocity.x * deltaTime;
            Vector2 move = new Vector2(distance, 0f);

            // On the ground the move follows the surface so slopes keep a steady speed.
            if (grounded)
            {
                move = new Vector2(groundNormal.y, -groundNormal.x) * distance;
            }

            for (int i = 0; i < MaxSlideIterations; i++)
            {
                float length = move.magnitude;
                if (length < 0.0001f)
                {
                    return;
                }

                if (!CastMove(ref position, move, out RaycastHit hit))
                {
                    return;
                }

                Vector2 normal = ((Vector2)hit.normal).normalized;
                float moved = Mathf.Max(hit.distance - parameters.skinWidth, 0f);
                Vector2 remaining = move / length * Mathf.Max(length - moved, 0f);

                if (grounded && normal.y >= parameters.MinGroundNormalY)
                {
                    // Walkable surface: keep going along it.
                    move = remaining - Vector2.Dot(remaining, normal) * normal;
                }
                else
                {
                    // Wall or ceiling: stop horizontal motion.
                    velocity.x = 0f;
                    return;
                }
            }
        }

        private void MoveVertically(ref Vector3 position, float distance)
        {
            if (Mathf.Abs(distance) < 0.0001f)
            {
                return;
            }

            Vector2 move = new Vector2(0f, distance);
            if (!CastMove(ref position, move, out RaycastHit hit))
            {
                return;
            }

            Vector2 normal = ((Vector2)hit.normal).normalized;

            bool movingUp = distance > 0f;
            velocity.y = 0f;

            if (movingUp)
            {
                return;
            }

            // Landing on a surface too steep to stand on: slide down along it.
            if (normal.y < parameters.MinGroundNormalY)
            {
                float moved = Mathf.Max(hit.distance - parameters.skinWidth, 0f);
                float remaining = Mathf.Max(Mathf.Abs(distance) - moved, 0f);
                Vector2 slide = new Vector2(normal.y, -normal.x);
                if (slide.y > 0f)
                {
                    slide = -slide;
                }

                if (remaining > 0.0001f)
                {
                    CastMove(ref position, slide * remaining, out _);
                }
            }
        }

        private void UpdateGround(ref Vector3 position, bool jumped)
        {
            bool wasGrounded = grounded;
            grounded = false;

            if (jumped || velocity.y > 0f)
            {
                return;
            }

            float probe = parameters.skinWidth + (wasGrounded ? parameters.groundSnapDistance : parameters.groundCheckDistance);

            if (!Cast(position, Vector2.down, probe, out RaycastHit hit))
            {
                return;
            }

            Vector2 normal = ((Vector2)hit.normal).normalized;
            if (normal.y < parameters.MinGroundNormalY)
            {
                return;
            }

            position.y -= Mathf.Max(hit.distance - parameters.skinWidth, 0f);
            grounded = true;
            groundNormal = normal;
            velocity.y = 0f;
        }

        // Moves the position along the direction until the first hit, leaving a skin gap.
        private bool CastMove(ref Vector3 position, Vector2 move, out RaycastHit hit)
        {
            float length = move.magnitude;
            Vector2 direction = move / length;

            if (!Cast(position, direction, length + parameters.skinWidth, out hit))
            {
                position += (Vector3)move;
                return false;
            }

            float moved = Mathf.Max(hit.distance - parameters.skinWidth, 0f);
            position += (Vector3)(direction * moved);
            return true;
        }

        // Casts the capsule and returns the nearest hit that is not this character.
        private bool Cast(Vector3 position, Vector2 direction, float distance, out RaycastHit nearest)
        {
            GetCapsulePoints(position, out Vector3 bottom, out Vector3 top, out float radius);

            int count = Physics.CapsuleCastNonAlloc(
                bottom,
                top,
                radius,
                direction,
                hitBuffer,
                distance,
                collisionMask,
                QueryTriggerInteraction.Ignore);

            nearest = default;
            bool found = false;
            float best = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = hitBuffer[i];
                if (candidate.collider.attachedRigidbody == body)
                {
                    continue;
                }

                if (candidate.distance < best)
                {
                    best = candidate.distance;
                    nearest = candidate;
                    found = true;
                }
            }

            return found;
        }

        private void GetCapsulePoints(Vector3 position, out Vector3 bottom, out Vector3 top, out float radius)
        {
            Vector3 scale = transform.lossyScale;
            radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float height = Mathf.Max(capsule.height * Mathf.Abs(scale.y), radius * 2f);
            float halfSegment = height * 0.5f - radius;

            Vector3 center = position + Vector3.Scale(capsule.center, scale);
            bottom = center + Vector3.down * halfSegment;
            top = center + Vector3.up * halfSegment;
        }
    }
}
