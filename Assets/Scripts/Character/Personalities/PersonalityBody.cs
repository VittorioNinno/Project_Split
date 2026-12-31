using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Applies a personality to the body: capsule size, movement values and size of the body.
    // A switch keeps the velocity and the position of the feet. It nudges the body sideways by a
    // small amount when the new capsule touches a wall, and refuses the switch when there is no room.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    [AddComponentMenu("Project Split/Character/Personality Body")]
    public class PersonalityBody : MonoBehaviour
    {
        private const float NudgeStep = 0.01f;

        [Header("References")]
        [Tooltip("Motor that receives the movement values of the personality.")]
        [SerializeField] private CharacterMotor motor;

        [Tooltip("Optional. Receives the abilities of each personality.")]
        [SerializeField] private CharacterAbilities abilities;

        [Header("Personality")]
        [Tooltip("Personality applied when the game starts.")]
        [SerializeField] private PersonalityDefinition initialPersonality;

        private CapsuleCollider capsule;
        private CapsuleCaster caster;

        // The personality that is active now, or null before the first one is applied.
        public PersonalityDefinition Current { get; private set; }

        // The active personality, or the one that will be applied when the game starts.
        public PersonalityDefinition Preview => Current != null ? Current : initialPersonality;

        // Raised after a personality was applied.
        public event Action<PersonalityDefinition> Applied;

        // Raised when a switch was refused because the new capsule does not fit.
        public event Action<PersonalityDefinition> Rejected;

        // Switches to a personality if its capsule fits. Returns false when the switch was refused.
        public bool TrySwitchTo(PersonalityDefinition target)
        {
            if (target == null || target.movementParams == null)
            {
                Debug.LogError("The personality is missing or has no movement parameters.", this);
                return false;
            }

            if (target == Current)
            {
                return true;
            }

            if (!TryFindPosition(target, out Vector3 position))
            {
                Rejected?.Invoke(target);
                return false;
            }

            ApplyAt(target, position);
            return true;
        }

        // Applies a personality without checking for room. Meant for the first personality.
        public void Apply(PersonalityDefinition target)
        {
            ApplyAt(target, GetPositionKeepingFeet(target));
        }

        private void Awake()
        {
            if (motor == null)
            {
                Debug.LogError("PersonalityBody needs a character motor. The component was disabled.", this);
                enabled = false;
                return;
            }

            capsule = GetComponent<CapsuleCollider>();
            caster = new CapsuleCaster(GetComponent<Rigidbody>(), capsule);
        }

        private void Start()
        {
            if (initialPersonality != null)
            {
                Apply(initialPersonality);
            }
        }

        private Vector3 GetPositionKeepingFeet(PersonalityDefinition target)
        {
            Vector3 position = transform.position;
            float feetHeight = position.y - capsule.height * 0.5f;
            position.y = feetHeight + target.capsuleHeight * 0.5f;
            return position;
        }

        // Finds where the new capsule can stand: in place first, then nudged sideways by the least amount.
        private bool TryFindPosition(PersonalityDefinition target, out Vector3 position)
        {
            caster.CollisionMask = motor.CollisionMask;
            position = GetPositionKeepingFeet(target);

            if (!IsBlocked(position, target))
            {
                return true;
            }

            float skin = target.movementParams.skinWidth;
            float maxShift = Mathf.Abs(target.capsuleRadius - capsule.radius) + skin;
            Vector3 start = transform.position;
            Vector3 centered = position;

            for (float shift = NudgeStep; shift <= maxShift + 0.0001f; shift += NudgeStep)
            {
                for (int side = 1; side >= -1; side -= 2)
                {
                    Vector3 candidate = centered + Vector3.right * (side * shift);
                    if (!IsBlocked(candidate, target) && IsPathClear(start, side, shift))
                    {
                        position = candidate;
                        return true;
                    }
                }
            }

            return false;
        }

        // The capsule is checked with half a skin of clearance, so the motor never starts inside a wall.
        private bool IsBlocked(Vector3 position, PersonalityDefinition target)
        {
            float clearance = target.movementParams.skinWidth * 0.5f;
            return caster.Overlaps(position, target.capsuleRadius + clearance, target.capsuleHeight);
        }

        // Sweeps the current capsule sideways, so a nudge can never carry the body through a wall.
        private bool IsPathClear(Vector3 start, int side, float distance)
        {
            return !caster.Cast(start, new Vector2(side, 0f), distance, out _);
        }

        private void ApplyAt(PersonalityDefinition target, Vector3 position)
        {
            capsule.height = target.capsuleHeight;
            capsule.radius = target.capsuleRadius;
            capsule.center = Vector3.zero;

            motor.Reposition(position);
            motor.ApplyParameters(target.movementParams);

            if (abilities != null)
            {
                abilities.SetAbilities(target.abilities);
            }

            Current = target;
            Applied?.Invoke(target);
        }
    }
}
