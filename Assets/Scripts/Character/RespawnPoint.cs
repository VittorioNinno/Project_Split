using UnityEngine;

namespace ProjectSplit.Character
{
    // A zone that sets where a character appears after falling. It acts when the character enters the zone.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [AddComponentMenu("Project Split/Level/Respawn Point")]
    public class RespawnPoint : MonoBehaviour
    {
        [Header("Respawn")]
        [Tooltip("Where the character appears. Leave empty to use the position of this object.")]
        [SerializeField] private Transform spawnPosition;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            FallRespawn respawn = other.GetComponentInParent<FallRespawn>();

            if (respawn != null)
            {
                Transform target = spawnPosition != null ? spawnPosition : transform;
                respawn.SetRespawnPosition(target.position);
            }
        }
    }
}
