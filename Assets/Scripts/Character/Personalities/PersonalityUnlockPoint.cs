using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // A zone that unlocks a personality the first time the body enters it. The marker then shrinks away.
    // The unlock stays after a respawn, because it is kept by the roster.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [AddComponentMenu("Project Split/Level/Personality Unlock Point")]
    public class PersonalityUnlockPoint : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Roster that receives the personality.")]
        [SerializeField] private PersonalityRoster roster;

        [Tooltip("Optional. Shape shown before the unlock. It shrinks away when the personality is unlocked.")]
        [SerializeField] private Transform marker;

        [Header("Unlock")]
        [Tooltip("Personality that becomes available.")]
        [SerializeField] private PersonalityDefinition personality;

        [Tooltip("Seconds the marker takes to shrink away.")]
        [Min(0.01f)]
        [SerializeField] private float effectDuration = 0.6f;

        private Vector3 markerScale;
        private float effectTime = -1f;

        public PersonalityDefinition Personality => personality;
        public bool IsTaken { get; private set; }

        // Raised once, when the personality is unlocked.
        public event Action<PersonalityDefinition> Taken;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            if (roster == null || personality == null)
            {
                Debug.LogError("PersonalityUnlockPoint needs a roster and a personality. The component was disabled.", this);
                enabled = false;
                return;
            }

            if (marker != null)
            {
                markerScale = marker.localScale;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsTaken || other.GetComponentInParent<PersonalityBody>() == null)
            {
                return;
            }

            IsTaken = true;
            roster.Unlock(personality);
            effectTime = 0f;
            Taken?.Invoke(personality);
        }

        private void Update()
        {
            if (effectTime < 0f || marker == null)
            {
                return;
            }

            effectTime += Time.deltaTime;
            float progress = Mathf.Clamp01(effectTime / effectDuration);
            marker.localScale = markerScale * (1f - progress * progress);

            if (progress >= 1f)
            {
                marker.gameObject.SetActive(false);
                effectTime = -1f;
            }
        }
    }
}
