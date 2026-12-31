using UnityEngine;

namespace ProjectSplit.Character
{
    // A short horizontal dash with no gravity. It breaks barriers in its way.
    [CreateAssetMenu(fileName = "Dash", menuName = "Project Split/Abilities/Dash")]
    public class DashAbility : AbilityDefinition
    {
        [Header("Dash")]
        [Tooltip("Horizontal speed during the dash, in units per second.")]
        [Min(0f)] public float speed = 18f;

        [Tooltip("How long the dash lasts, in seconds.")]
        [Min(0.01f)] public float duration = 0.22f;

        [Tooltip("Seconds after the start of a dash before the next one can start.")]
        [Min(0f)] public float cooldown = 0.4f;

        [Header("After the dash")]
        [Tooltip("How fast the extra speed is lost on the ground when the dash ends, in units per second squared.")]
        [Min(0f)] public float exitDecelerationOnGround = 40f;

        [Tooltip("How fast the extra speed is lost in the air when the dash ends, in units per second squared.")]
        [Min(0f)] public float exitDecelerationInAir = 12f;

        // Distance covered by one dash on flat ground.
        public float Distance => speed * duration;
    }
}
