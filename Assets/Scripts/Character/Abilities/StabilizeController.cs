using UnityEngine;

namespace ProjectSplit.Character
{
    // Keeps the wait between two uses of Stabilize. It belongs to the character, so changing personality does not skip it.
    public class StabilizeController
    {
        private float cooldownLeft;

        public float CooldownLeft => cooldownLeft;

        public void Tick(float deltaTime)
        {
            cooldownLeft = Mathf.Max(0f, cooldownLeft - deltaTime);
        }

        // Starts the wait and returns true when the ability can be used now.
        public bool TryStart(StabilizeAbility ability)
        {
            if (ability == null || cooldownLeft > 0f)
            {
                return false;
            }

            cooldownLeft = ability.cooldown;
            return true;
        }
    }
}
