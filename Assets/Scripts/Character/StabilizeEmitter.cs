using UnityEngine;

namespace ProjectSplit.Character
{
    // Carries out Stabilize: when the character uses it, plays the wave and stabilizes the platforms in reach.
    // The distance is measured to the nearest point of each platform, the same radius the wave grows to.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Stabilize Emitter")]
    public class StabilizeEmitter : MonoBehaviour
    {
        private const int BufferSize = 32;

        [Header("References")]
        [Tooltip("The abilities of the character. Required.")]
        [SerializeField] private CharacterAbilities abilities;

        [Tooltip("The wave that shows the reach of the ability. The wave is skipped when it is missing.")]
        [SerializeField] private StabilizeWave wave;

        private readonly Collider[] found = new Collider[BufferSize];

        // Platforms stabilized by the last use.
        public int LastCount { get; private set; }

        private void OnEnable()
        {
            if (abilities == null)
            {
                Debug.LogError("StabilizeEmitter needs the CharacterAbilities of the character. The component was disabled.", this);
                enabled = false;
                return;
            }

            abilities.StabilizeUsed += Stabilize;
        }

        private void OnDisable()
        {
            if (abilities != null)
            {
                abilities.StabilizeUsed -= Stabilize;
            }
        }

        private void Stabilize(StabilizeAbility ability)
        {
            if (wave != null)
            {
                wave.Play(ability.radius, ability.waveDuration);
            }

            LastCount = 0;
            int count = Physics.OverlapSphereNonAlloc(transform.position, ability.radius, found, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                UnstablePlatform platform = found[i].GetComponentInParent<UnstablePlatform>();
                if (platform == null || !IsWithinReach(found[i], ability.radius))
                {
                    continue;
                }

                platform.Stabilize(ability.duration);
                LastCount++;
            }
        }

        // Checks the distance to the nearest point of the collider, so the result matches the wave.
        private bool IsWithinReach(Collider collider, float radius)
        {
            Vector3 nearest = collider.ClosestPoint(transform.position);
            return (nearest - transform.position).sqrMagnitude <= radius * radius;
        }
    }
}
