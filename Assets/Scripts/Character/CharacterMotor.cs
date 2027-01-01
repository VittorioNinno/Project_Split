using System;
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

        [Header("Abilities")]
        [Tooltip("Optional. Gives the character the abilities of its personality, such as the double jump and the wall jump.")]
        [SerializeField] private CharacterAbilities abilities;

        [Header("Collision")]
        [Tooltip("Layers the character collides with.")]
        [SerializeField] private LayerMask collisionMask = ~0;

        private readonly JumpController jump = new JumpController();
        private readonly SpeedFade platformSpeedFade = new SpeedFade();

        private Rigidbody body;
        private CapsuleCaster caster;
        private CollisionMover mover;
        private PlatformRider rider;
        private Collider groundCollider;
        private KinematicPlatform wallPlatform;
        private KinematicPlatform slipPlatform;
        private float departureUp;
        private float lockedZ;
        private Vector2 velocity;
        private bool grounded;
        private Vector2 groundNormal = Vector2.up;

        public Vector2 Velocity => velocity;
        public bool IsGrounded => grounded;

        // The moving platform under the feet, or null. While it is set, the horizontal speed is relative to the platform.
        public KinematicPlatform Platform => rider != null ? rider.Current : null;

        // Raised when a platform presses the character against something and the character cannot be freed.
        public event Action Squeezed;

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
                velocity.y *= Mathf.Sqrt(newParameters.Gravity / parameters.Gravity);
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
            abilities?.Dash.Cancel();
            platformSpeedFade.Cancel();
            rider?.Clear();
            departureUp = 0f;
            wallPlatform = null;
            slipPlatform = null;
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
            rider = new PlatformRider(caster, GetComponent<CapsuleCollider>());
            lockedZ = transform.position.z;
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            caster.CollisionMask = collisionMask;

            Vector3 position = body.position;
            position.z = lockedZ;

            jump.UpdateTimers(parameters, grounded, input.ConsumeJumpPressed(), deltaTime);
            UpdateAbilities(position, deltaTime);
            bool fadingAtStart = IsFading;
            UpdateHorizontalSpeed(deltaTime);
            SlipOffTooFastPlatform();

            bool jumped = jump.TryStartJump(parameters, position.y, out float jumpSpeed);
            if (jumped)
            {
                velocity.y = jumpSpeed + (grounded ? rider.UpwardSpeed : departureUp);
                TakePlatformSpeedForJump();
                departureUp = 0f;
                grounded = false;
                abilities?.Dash.End();
            }
            else
            {
                jumped = TryJumpInAir(position);
            }

            if (fadingAtStart)
            {
                ApplyFade(deltaTime);
            }

            VerticalStep step = CalculateVerticalStep(position, deltaTime);
            velocity.y = step.Speed;

            bool dashing = abilities != null && abilities.IsDashing;
            if (mover.MoveHorizontally(ref position, velocity.x * deltaTime, grounded, groundNormal, parameters, dashing))
            {
                velocity.x = 0f;
                abilities?.Dash.Cancel();
            }

            if (mover.MoveVertically(ref position, step.Distance, parameters))
            {
                velocity.y = 0f;
            }

            UpdateGround(ref position, jumped);
            UpdatePlatformContact(ref position);

            if (!rider.Resolve(ref position, parameters))
            {
                Squeezed?.Invoke();
                return;
            }

            if (abilities != null)
            {
                abilities.RestoreOnGround(grounded);
            }

            body.MovePosition(position);
        }

        // The character on top of a platform that is too fast to stand on slides away from its middle.
        private void SlipOffTooFastPlatform()
        {
            if (slipPlatform == null || (abilities != null && abilities.IsDashing))
            {
                return;
            }

            float side = body.position.x >= slipPlatform.PlannedPosition.x ? 1f : -1f;
            velocity.x = side * parameters.slipOffSpeed;
        }

        // A dash sets the horizontal speed. After it the extra speed fades away, and a wall jump locks the control.
        // In every other case the player runs.
        private void UpdateHorizontalSpeed(float deltaTime)
        {
            if (abilities != null && abilities.IsDashing)
            {
                platformSpeedFade.Cancel();
                velocity.x = abilities.Dash.Direction * abilities.Dash.Speed;
                return;
            }

            // While the extra speed fades, the fade is applied after the jumps of the step, see ApplyFade.
            if (!IsFading && !IsControlLocked)
            {
                velocity.x = RunController.CalculateSpeed(parameters, velocity.x, input.Move, grounded, deltaTime);
            }
        }

        private bool IsControlLocked => abilities != null && abilities.IsControlLocked;

        // True while extra speed from a dash or from a moving platform is being lost.
        private bool IsFading => platformSpeedFade.IsActive || (abilities != null && abilities.Dash.IsDecaying);

        // Fades the extra speed of a dash or of a platform. A jump of the same step is counted first, so it keeps
        // all the speed and the fade uses the rate of the air. A wall jump has already ended the fade and set its own push.
        private void ApplyFade(float deltaTime)
        {
            if (abilities != null && abilities.Dash.IsDecaying)
            {
                velocity.x = abilities.Dash.ApplyDecay(velocity.x, parameters.maxRunSpeed, input.Move, grounded, deltaTime);
            }
            else if (platformSpeedFade.IsActive)
            {
                velocity.x = platformSpeedFade.Apply(velocity.x, parameters.maxRunSpeed, input.Move, grounded, deltaTime);
            }
            else
            {
                return;
            }

            if (!IsFading && !IsControlLocked)
            {
                velocity.x = RunController.CalculateSpeed(parameters, velocity.x, input.Move, grounded, deltaTime);
            }
        }

        // Gravity is suspended during a dash.
        private VerticalStep CalculateVerticalStep(Vector3 position, float deltaTime)
        {
            if (abilities != null && abilities.IsDashing)
            {
                return new VerticalStep(0f, 0f);
            }

            float slideLimit = abilities != null ? abilities.GetSlideLimit(input.Move, velocity.y) : float.PositiveInfinity;
            return jump.CalculateVerticalStep(parameters, velocity.y, grounded, input.JumpHeld, position.y, deltaTime, slideLimit);
        }

        // Refreshes the timers of the abilities and the wall the character is touching.
        private void UpdateAbilities(Vector3 position, float deltaTime)
        {
            if (abilities == null)
            {
                return;
            }

            int wallSide = 0;
            WallJumpAbility wallJump = abilities.WallJumpAbility;
            if (wallJump != null && !grounded)
            {
                float distance = parameters.skinWidth + wallJump.checkDistance;
                wallSide = mover.FindWallSide(position, distance, wallJump.maxWallAngle, Math.Sign(input.Move), out Collider wall);
                if (wallSide != 0)
                {
                    wallPlatform = rider.FindPlatform(wall);
                    if (wallPlatform != null && !wallPlatform.CarriesCharacters)
                    {
                        wallPlatform = null;
                        wallSide = 0;
                    }
                }
            }
            else if (grounded)
            {
                wallPlatform = null;
            }

            abilities.BeginStep(grounded, wallSide, deltaTime);
            abilities.UpdateActiveAbility(grounded, input.Move, input.ConsumeAbilityPressed(), deltaTime);
        }

        // Uses the wall jump or the double jump when the jump button was pressed in the air.
        // The wall jump comes first. A press made just before landing is kept for the jump from the ground.
        private bool TryJumpInAir(Vector3 position)
        {
            if (abilities == null || grounded || !jump.HasPendingPress)
            {
                return false;
            }

            if (abilities.TryWallJump(parameters, out Vector2 wallJumpVelocity))
            {
                velocity = wallJumpVelocity;
                InheritFromWallPlatform();
                platformSpeedFade.Cancel();
                jump.BeginAirJump(position.y);
                return true;
            }

            if (!abilities.CanDoubleJump || WillLandBeforeTheBufferEnds(position))
            {
                return false;
            }

            if (abilities.TryDoubleJump(parameters, out float doubleJumpSpeed))
            {
                velocity.y = doubleJumpSpeed;
                jump.BeginAirJump(position.y);
                abilities.Dash.End();
                return true;
            }

            return false;
        }

        private bool WillLandBeforeTheBufferEnds(Vector3 position)
        {
            float riseDistance = velocity.y > 0f ? velocity.y * velocity.y / (2f * parameters.Gravity) : 0f;
            float maxDistance = parameters.maxFallSpeed * parameters.jumpBufferTime + riseDistance + 0.5f;
            float distance = mover.GetDistanceToGround(position, maxDistance, parameters.skinWidth);
            float timeToLand = jump.TimeToLand(parameters, velocity.y, distance);

            return timeToLand <= parameters.jumpBufferTime;
        }

        private void UpdateGround(ref Vector3 position, bool jumped)
        {
            bool wasGrounded = grounded;
            grounded = false;
            groundCollider = null;
            slipPlatform = null;

            if (jumped || velocity.y > 0f)
            {
                return;
            }

            if (mover.TryFindGround(ref position, wasGrounded, parameters, out Vector2 normal, out groundCollider))
            {
                KinematicPlatform platform = rider.FindPlatform(groundCollider);
                if (platform != null && !platform.CarriesCharacters)
                {
                    // Solid but not ground: no jump, no coyote time, no recharge, and the character slides off.
                    slipPlatform = platform;
                    groundCollider = null;
                    return;
                }

                grounded = true;
                groundNormal = normal;
                velocity.y = 0f;
            }
        }

        // While the character stands on a platform its horizontal speed is relative to the platform.
        // When the platform under the feet changes, the speed is changed to the new frame, so the character
        // keeps its real speed: landing removes the platform speed and leaving gives it back.
        // The character then moves with the platform it stands on, or with the one it just left.
        private void UpdatePlatformContact(ref Vector3 position)
        {
            KinematicPlatform previous = rider.Current;
            rider.SetPlatform(grounded ? rider.FindPlatform(groundCollider) : null);
            KinematicPlatform next = rider.Current;

            if (grounded)
            {
                departureUp = 0f;
            }

            if (previous != next)
            {
                velocity.x += (previous != null ? previous.Velocity.x : 0f) - (next != null ? next.Velocity.x : 0f);

                if (next == null)
                {
                    LeavePlatform(previous);
                }
            }

            rider.Carry(ref position, next != null ? next : previous, parameters.skinWidth);
        }

        // A jump from a platform takes the speed of the platform before the character moves in that step.
        private void TakePlatformSpeedForJump()
        {
            KinematicPlatform platform = grounded ? rider.Current : null;
            if (platform == null)
            {
                return;
            }

            velocity.x += platform.Velocity.x;
            rider.Clear();
            StartPlatformSpeedFade();
        }

        // Walking off a platform gives the character its speed. Only the upward speed is kept.
        private void LeavePlatform(KinematicPlatform platform)
        {
            departureUp = Mathf.Max(platform.Velocity.y, 0f);
            velocity.y += departureUp;
            StartPlatformSpeedFade();
        }

        // The speed taken from a platform fades like the speed of a dash, unless a dash is already doing it.
        private void StartPlatformSpeedFade()
        {
            bool dashInvolved = abilities != null && (abilities.IsDashing || abilities.Dash.IsDecaying);

            if (Mathf.Abs(velocity.x) > 0f && !dashInvolved)
            {
                platformSpeedFade.Begin(parameters.platformSpeedDecelerationOnGround, parameters.platformSpeedDecelerationInAir);
            }
        }

        private void InheritFromWallPlatform()
        {
            if (wallPlatform == null)
            {
                return;
            }

            velocity.x += wallPlatform.Velocity.x;
            velocity.y += Mathf.Max(wallPlatform.Velocity.y, 0f);
        }
    }
}
