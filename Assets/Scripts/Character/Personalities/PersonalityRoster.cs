using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Keeps which personalities the player can use. A level unlocks them one by one.
    // In co-op each body holds one personality and the roster is not used.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Personality Roster")]
    public class PersonalityRoster : MonoBehaviour
    {
        [Header("Personalities")]
        [Tooltip("Personalities that can be used from the start of the level.")]
        [SerializeField] private PersonalityDefinition[] unlockedAtStart = new PersonalityDefinition[0];

        private readonly List<PersonalityDefinition> unlocked = new List<PersonalityDefinition>();

        // The personalities that can be used now, in the order they were unlocked.
        public IReadOnlyList<PersonalityDefinition> Unlocked => unlocked;

        // Raised when a personality becomes available.
        public event Action<PersonalityDefinition> PersonalityUnlocked;

        public bool IsUnlocked(PersonalityDefinition personality)
        {
            return personality != null && unlocked.Contains(personality);
        }

        // Makes a personality available. Returns false when it was missing or already unlocked.
        public bool Unlock(PersonalityDefinition personality)
        {
            if (personality == null || unlocked.Contains(personality))
            {
                return false;
            }

            unlocked.Add(personality);
            PersonalityUnlocked?.Invoke(personality);
            return true;
        }

        private void Awake()
        {
            foreach (PersonalityDefinition personality in unlockedAtStart)
            {
                if (personality != null && !unlocked.Contains(personality))
                {
                    unlocked.Add(personality);
                }
            }
        }
    }
}
