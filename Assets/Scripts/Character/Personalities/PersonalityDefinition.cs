using UnityEngine;

namespace ProjectSplit.Character
{
    // Everything that makes one personality different: name, color, movement and body size.
    [CreateAssetMenu(fileName = "Personality", menuName = "Project Split/Personality Definition")]
    public class PersonalityDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name shown to the player.")]
        public string personalityName = "Personality";

        [Tooltip("Color of the character body.")]
        public Color color = Color.white;

        [Header("Movement")]
        [Tooltip("Movement values used while this personality is active.")]
        public MovementParams movementParams;

        [Header("Abilities")]
        [Tooltip("Abilities the character has while this personality is active. Use at most one of each kind.")]
        public AbilityDefinition[] abilities = new AbilityDefinition[0];

        [Header("Body")]
        [Tooltip("Total height of the collision capsule, in units.")]
        [Min(0.2f)] public float capsuleHeight = 2f;

        [Tooltip("Radius of the collision capsule, in units.")]
        [Min(0.1f)] public float capsuleRadius = 0.5f;

        private void OnValidate()
        {
            capsuleHeight = Mathf.Max(capsuleHeight, capsuleRadius * 2f);
        }
    }
}
