using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // The times of the cycle of instability, shared by every stabilizable object.
    [Serializable]
    public class StabilitySettings
    {
        [Tooltip("Seconds the object takes to reach its ordered position after it is stabilized.")]
        [Min(0.01f)] public float settleDuration = 0.8f;

        [Tooltip("Seconds the object takes to become fully unstable when the stable time ends.")]
        [Min(0.01f)] public float destabilizeDuration = 2f;

        [Tooltip("Seconds before the end of the stable time in which the object warns that it is about to end.")]
        [Min(0f)] public float warningTime = 1f;

        [Tooltip("Optional. When above zero, the stable time of this object, in seconds, instead of the time of the ability.")]
        [Min(0f)] public float ownDuration;

        public StabilitySettings()
        {
        }

        public StabilitySettings(float settleDuration, float destabilizeDuration, float warningTime)
        {
            this.settleDuration = settleDuration;
            this.destabilizeDuration = destabilizeDuration;
            this.warningTime = warningTime;
        }

        // The stable time to use for an ability that asks for the given time.
        public float ResolveDuration(float abilityDuration)
        {
            return ownDuration > 0f ? ownDuration : abilityDuration;
        }
    }
}
