using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // The extra space shown in the direction of movement. It moves smoothly to the other side when the character turns.
    public class HorizontalLook
    {
        private const float MinimumSpeed = 0.1f;

        private float facing = 1f;
        private float opposingTime;
        private float offset;
        private float velocity;

        // Signed distance from the character, positive toward the right.
        public float Offset => offset;

        // Clears the offset and faces the direction of the given speed.
        public void Reset(float speed)
        {
            offset = 0f;
            velocity = 0f;
            opposingTime = 0f;
            if (Mathf.Abs(speed) > MinimumSpeed)
            {
                facing = Mathf.Sign(speed);
            }
        }

        public void Update(float speed, float maxLook, SideCameraProfile profile, float deltaTime)
        {
            UpdateFacing(speed, profile.turnDelay, deltaTime);

            float speedShare = Mathf.Clamp01(Mathf.Abs(speed) / profile.lookAheadSpeed);
            float target = facing * maxLook * Mathf.Max(profile.idleLookFraction, speedShare);
            offset = Mathf.SmoothDamp(offset, target, ref velocity, profile.lookSmoothTime, Mathf.Infinity, deltaTime);
        }

        // The facing changes only after the opposite direction is held for a short time, so a tap does not turn the view.
        private void UpdateFacing(float speed, float turnDelay, float deltaTime)
        {
            if (Mathf.Abs(speed) <= MinimumSpeed || Mathf.Sign(speed) == facing)
            {
                opposingTime = 0f;
                return;
            }

            opposingTime += deltaTime;
            if (opposingTime >= turnDelay)
            {
                facing = Mathf.Sign(speed);
                opposingTime = 0f;
            }
        }
    }
}
