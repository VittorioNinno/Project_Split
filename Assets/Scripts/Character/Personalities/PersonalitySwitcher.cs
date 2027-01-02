using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Switches personality from player input, in a loop, with no cooldown.
    // In co-op each body has one personality and this component is not used.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Personality Switcher")]
    public class PersonalitySwitcher : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Input that asks for the previous or the next personality.")]
        [SerializeField] private CharacterInput input;

        [Tooltip("Body that receives the personality.")]
        [SerializeField] private PersonalityBody body;

        [Tooltip("Optional. When set, only the unlocked personalities can be selected.")]
        [SerializeField] private PersonalityRoster roster;

        [Header("Personalities")]
        [Tooltip("Personalities in the order they are cycled through.")]
        [SerializeField] private PersonalityDefinition[] personalities = new PersonalityDefinition[0];

        private void Awake()
        {
            if (input == null || body == null)
            {
                Debug.LogError("PersonalitySwitcher needs an input and a body. The component was disabled.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            input.PersonalityStepRequested += Step;
        }

        private void OnDisable()
        {
            input.PersonalityStepRequested -= Step;
        }

        // Moves to the previous (-1) or the next (+1) available personality. A refused switch keeps the current one.
        private void Step(int direction)
        {
            int count = personalities.Length;
            int index = Array.IndexOf(personalities, body.Current);

            if (index < 0)
            {
                index = direction > 0 ? -1 : count;
            }

            for (int attempt = 0; attempt < count; attempt++)
            {
                index = (index + direction + count) % count;

                if (roster == null || roster.IsUnlocked(personalities[index]))
                {
                    body.TrySwitchTo(personalities[index]);
                    return;
                }
            }
        }
    }
}
