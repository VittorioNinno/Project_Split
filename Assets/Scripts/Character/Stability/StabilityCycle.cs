using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // The cycle of an object that is unstable until it is stabilized: it goes to its ordered position, stays there
    // for a while, warns that the time is ending and becomes unstable again. The owner reads the state and the strength
    // of the instability and decides what they look like.
    public class StabilityCycle
    {
        private const float MinimumDuration = 0.01f;

        private readonly StabilitySettings settings;

        private float rawInstability = 1f;
        private float holdDuration;
        private float holdLeft;

        public StabilityCycle(StabilitySettings settings)
        {
            this.settings = settings;
        }

        public StabilityState State { get; private set; } = StabilityState.Unstable;

        // Raised when the state changes, with the new state.
        public event Action<StabilityState> StateChanged;

        // How strong the instability is, from 0 (ordered position) to 1 (full instability).
        public float Instability => Smooth(rawInstability);

        // Seconds left of the stable time. It is 0 while the object is not stable.
        public float StableTimeLeft => State == StabilityState.Stable ? holdLeft : 0f;

        // True in the last seconds of the stable time.
        public bool IsWarning => State == StabilityState.Stable && holdLeft <= settings.warningTime;

        // Goes from 0 at the start of the warning to 1 at the end of the stable time, and is 0 when there is no warning.
        public float WarningProgress => IsWarning && settings.warningTime > 0f ? 1f - Mathf.Clamp01(holdLeft / settings.warningTime) : 0f;

        // Stabilizes for the given time, which starts when the ordered position is reached.
        // Using it on an object that is already stable starts the time again.
        public void Stabilize(float duration)
        {
            holdDuration = Mathf.Max(duration, 0f);

            if (State == StabilityState.Stable)
            {
                holdLeft = holdDuration;
                return;
            }

            SetState(StabilityState.Settling);
        }

        public void Advance(float deltaTime)
        {
            switch (State)
            {
                case StabilityState.Settling:
                    rawInstability = Mathf.MoveTowards(rawInstability, 0f, deltaTime / Mathf.Max(settings.settleDuration, MinimumDuration));
                    if (rawInstability <= 0f)
                    {
                        holdLeft = holdDuration;
                        SetState(StabilityState.Stable);
                    }
                    break;

                case StabilityState.Stable:
                    holdLeft -= deltaTime;
                    if (holdLeft <= 0f)
                    {
                        holdLeft = 0f;
                        SetState(StabilityState.Destabilizing);
                    }
                    break;

                case StabilityState.Destabilizing:
                    rawInstability = Mathf.MoveTowards(rawInstability, 1f, deltaTime / Mathf.Max(settings.destabilizeDuration, MinimumDuration));
                    if (rawInstability >= 1f)
                    {
                        SetState(StabilityState.Unstable);
                    }
                    break;
            }
        }

        private void SetState(StabilityState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }

        private static float Smooth(float value)
        {
            return value * value * (3f - 2f * value);
        }
    }
}
