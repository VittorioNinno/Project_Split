using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // A barrier that only a dash can break. It comes back after the character respawns,
    // as soon as no character stands in its space.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [AddComponentMenu("Project Split/Level/Breakable Barrier")]
    public class BreakableBarrier : MonoBehaviour
    {
        private const int OverlapBufferSize = 8;

        [Header("Restore")]
        [Tooltip("Characters whose respawn brings the barrier back. Leave empty for a barrier that stays broken.")]
        [SerializeField] private FallRespawn[] respawns = new FallRespawn[0];

        private readonly Collider[] overlaps = new Collider[OverlapBufferSize];

        private Collider barrierCollider;
        private Renderer[] renderers;
        private Vector3 center;
        private Vector3 halfExtents;
        private bool restorePending;

        // True while the barrier is broken.
        public bool IsBroken { get; private set; }

        // Raised when the barrier is broken.
        public event Action Broken;

        // Raised when the barrier is back.
        public event Action Restored;

        // Breaks the barrier. It does nothing when the barrier is already broken.
        public void Break()
        {
            if (IsBroken)
            {
                return;
            }

            IsBroken = true;
            SetSolid(false);
            Broken?.Invoke();
        }

        private void Awake()
        {
            barrierCollider = GetComponent<Collider>();
            renderers = GetComponentsInChildren<Renderer>();
            center = barrierCollider.bounds.center;
            halfExtents = barrierCollider.bounds.extents;
        }

        private void OnEnable()
        {
            foreach (FallRespawn respawn in respawns)
            {
                if (respawn != null)
                {
                    respawn.Respawned += RequestRestore;
                }
            }
        }

        private void OnDisable()
        {
            foreach (FallRespawn respawn in respawns)
            {
                if (respawn != null)
                {
                    respawn.Respawned -= RequestRestore;
                }
            }
        }

        private void FixedUpdate()
        {
            if (restorePending && IsBroken && !IsOccupied())
            {
                restorePending = false;
                IsBroken = false;
                SetSolid(true);
                Restored?.Invoke();
            }
        }

        private void RequestRestore()
        {
            restorePending = IsBroken;
        }

        private void SetSolid(bool solid)
        {
            barrierCollider.enabled = solid;

            foreach (Renderer barrierRenderer in renderers)
            {
                barrierRenderer.enabled = solid;
            }
        }

        // True while a character overlaps the space of the barrier.
        private bool IsOccupied()
        {
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlaps, transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (overlaps[i].GetComponentInParent<CharacterMotor>() != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
