using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // The colors and the shake of a stabilizable object: one color while unstable, one while stable, and a flashing
    // color with a growing shake in the warning before the stable time ends.
    [Serializable]
    public class StabilityLook
    {
        private const float ShakeSpeed = 53f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("Color while the object is unstable.")]
        public Color unstableColor = new Color(1f, 0.55f, 0.15f);

        [Tooltip("Color while the object is stable.")]
        public Color stableColor = new Color(0.3f, 0.85f, 0.4f);

        [Tooltip("Color the object flashes to during the warning.")]
        public Color warningColor = new Color(1f, 0.2f, 0.2f);

        [Tooltip("How many times per second the color flashes during the warning.")]
        [Min(0f)] public float warningFlashRate = 6f;

        [Tooltip("How far the look shakes at the end of the warning. It only moves the look, not the collider.")]
        [Min(0f)] public float warningShake = 0.06f;

        // The color for the state of a cycle at a time.
        public Color GetColor(StabilityCycle cycle, float time)
        {
            if (cycle.IsWarning)
            {
                float flash = 0.5f + 0.5f * Mathf.Sin(time * warningFlashRate * Mathf.PI * 2f);
                return Color.Lerp(stableColor, warningColor, flash);
            }

            return Color.Lerp(stableColor, unstableColor, cycle.Instability);
        }

        // The shake of the look. It is zero outside the warning and grows during it, so it can be told without the colors.
        public Vector3 GetShake(StabilityCycle cycle, float time)
        {
            float growth = cycle.WarningProgress;
            if (growth <= 0f)
            {
                return Vector3.zero;
            }

            float t = time * ShakeSpeed;
            return new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.3f + 1f), 0f) * (warningShake * growth);
        }

        // Gives the color to renderers through a property block, so materials are not copied.
        public static void Paint(Renderer[] renderers, MaterialPropertyBlock block, Color color)
        {
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);

            foreach (Renderer target in renderers)
            {
                target.SetPropertyBlock(block);
            }
        }
    }
}
