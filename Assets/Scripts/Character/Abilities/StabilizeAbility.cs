using UnityEngine;

namespace ProjectSplit.Character
{
    // Calms the unstable platforms near the character for a while.
    [CreateAssetMenu(fileName = "Stabilize", menuName = "Project Split/Abilities/Stabilize")]
    public class StabilizeAbility : AbilityDefinition
    {
        [Header("Stabilize")]
        [Tooltip("Distance from the character to the nearest point of a platform in which the platform is stabilized, in units.")]
        [Min(0f)] public float radius = 6f;

        [Tooltip("How long a platform stays stable once it is at its ordered position, in seconds.")]
        [Min(0.01f)] public float duration = 4f;

        [Tooltip("Seconds after a use before the ability can be used again.")]
        [Min(0f)] public float cooldown = 1f;

        [Header("Wave")]
        [Tooltip("Seconds the wave takes to grow to the full radius.")]
        [Min(0.01f)] public float waveDuration = 0.35f;
    }
}
