using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Keeps a distance under a limit without a sudden stop.
    public static class SoftLimit
    {
        // Returns the value unchanged up to the start of the soft range, then bends it smoothly toward the limit.
        // The result never reaches the limit and has no corner where the bend starts.
        public static float Apply(float value, float limit, float softness)
        {
            if (limit <= 0f)
            {
                return 0f;
            }

            float magnitude = Mathf.Abs(value);
            float kneeStart = limit * (1f - softness);
            if (magnitude <= kneeStart)
            {
                return value;
            }

            float range = limit - kneeStart;
            float bent = kneeStart + range * (float)System.Math.Tanh((magnitude - kneeStart) / range);
            return Mathf.Sign(value) * bent;
        }
    }
}
