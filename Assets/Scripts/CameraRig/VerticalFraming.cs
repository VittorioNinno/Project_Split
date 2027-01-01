using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Decides the height the camera looks at. Jumps do not move it: it follows when the character lands at another height,
    // when the feet leave a band around the reference height, and while the character rides a moving platform.
    public class VerticalFraming
    {
        private float referenceHeight;
        private bool wasGrounded = true;
        private float peakHeight;
        private float fallLook;
        private float fallLookVelocity;

        // Height of the feet that the camera keeps in view.
        public float ReferenceHeight => referenceHeight;

        // Extra distance looked down while falling. It is zero or negative.
        public float FallLook => fallLook;

        public void Reset(float feetHeight)
        {
            referenceHeight = feetHeight;
            peakHeight = feetHeight;
            wasGrounded = true;
            fallLook = 0f;
            fallLookVelocity = 0f;
        }

        public void Update(float feetHeight, float verticalSpeed, bool grounded, float visibleHeight, SideCameraProfile profile, float deltaTime)
        {
            FollowFeet(feetHeight, grounded, visibleHeight, profile);
            UpdateFallLook(feetHeight, verticalSpeed, grounded, visibleHeight, profile, deltaTime);
        }

        private void FollowFeet(float feetHeight, bool grounded, float visibleHeight, SideCameraProfile profile)
        {
            bool landed = grounded && !wasGrounded;
            wasGrounded = grounded;

            float above = grounded ? profile.groundTolerance : profile.bandAboveHeights * visibleHeight;
            float below = grounded ? profile.groundTolerance : profile.bandBelowHeights * visibleHeight;

            if (landed && Mathf.Abs(feetHeight - referenceHeight) > profile.groundTolerance)
            {
                referenceHeight = feetHeight;
            }
            else if (feetHeight > referenceHeight + above)
            {
                referenceHeight = feetHeight - above;
            }
            else if (feetHeight < referenceHeight - below)
            {
                referenceHeight = feetHeight + below;
            }
        }

        private void UpdateFallLook(float feetHeight, float verticalSpeed, bool grounded, float visibleHeight, SideCameraProfile profile, float deltaTime)
        {
            float fallShare = 0f;
            if (!grounded)
            {
                peakHeight = Mathf.Max(peakHeight, feetHeight);
                float fallen = peakHeight - feetHeight;
                float distanceShare = Mathf.InverseLerp(profile.fallLookStartHeights * visibleHeight, profile.fallLookFullHeights * visibleHeight, fallen);
                float speedShare = Mathf.InverseLerp(profile.fallLookStartSpeed, profile.fallLookFullSpeed, -verticalSpeed);
                fallShare = distanceShare * speedShare;
            }
            else
            {
                peakHeight = feetHeight;
            }

            float target = -fallShare * profile.fallLookHeights * visibleHeight;
            fallLook = Mathf.SmoothDamp(fallLook, target, ref fallLookVelocity, profile.fallLookSmoothTime, Mathf.Infinity, deltaTime);
        }
    }
}
