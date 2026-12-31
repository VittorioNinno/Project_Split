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

        // Moves to the previous (-1) or the next (+1) personality. A refused switch keeps the current one.
        private void Step(int direction)
        {
            int count = personalities.Length;
            if (count == 0)
            {
                return;
            }

            int index = Array.IndexOf(personalities, body.Current);
            int next = index < 0 ? (direction > 0 ? 0 : count - 1) : (index + direction + count) % count;
            body.TrySwitchTo(personalities[next]);
        }
    }
}
