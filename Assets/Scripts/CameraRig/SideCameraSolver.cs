using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Works out where the side camera stands. It follows the feet of the subject, shows more space in the direction
    // of movement, ignores small jumps and always keeps the subject inside a safety margin of the view.
    public class SideCameraSolver
    {
        // The look ahead never takes more than this share of the horizontal safety margin.
        private const float MaxLookShareOfMargin = 0.6f;

        private readonly SideCameraProfile profile;
        private readonly HorizontalLook look = new HorizontalLook();
        private readonly VerticalFraming vertical = new VerticalFraming();

        private Vector2 smoothed;
        private Vector2 center;
        private Vector2 centerVelocity;
        private float distance;
        private float distanceVelocity;
        private Vector2 zoneOffset;
        private Vector2 zoneOffsetVelocity;
        private float lookScale;
        private float lookScaleVelocity;

        public SideCameraSolver(SideCameraProfile profile)
        {
            this.profile = profile;
        }

        public SideCameraProfile Profile => profile;

        // Middle of the view, in world units.
        public Vector2 Center => center;

        // Distance of the camera from the plane of the subject.
        public float Distance => distance;

        // Puts the camera exactly where it wants to be, with no movement. Used at the start and after a respawn.
        public void Snap(SubjectState subject, ZoneSettings zone, float fieldOfView)
        {
            distance = zone.Distance;
            zoneOffset = zone.Offset;
            lookScale = zone.LookAheadScale;
            distanceVelocity = 0f;
            zoneOffsetVelocity = Vector2.zero;
            lookScaleVelocity = 0f;
            centerVelocity = Vector2.zero;

            look.Reset(subject.Velocity.x);
            vertical.Reset(subject.FeetPosition.y);
            smoothed = GetTarget(subject, GetVisibleHeight(fieldOfView));
            center = smoothed;
        }

        public void Update(SubjectState subject, ZoneSettings zone, float fieldOfView, float aspect, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            BlendZone(zone, deltaTime);

            float visibleHeight = GetVisibleHeight(fieldOfView);
            float visibleHalfWidth = visibleHeight * aspect * 0.5f;

            float maxLook = Mathf.Min(profile.lookAheadHeights * visibleHeight * lookScale, visibleHalfWidth * profile.safeHalfWidth * MaxLookShareOfMargin);
            look.Update(subject.Velocity.x, maxLook, profile, deltaTime);
            vertical.Update(subject.FeetPosition.y, subject.Velocity.y, subject.IsGrounded, visibleHeight, profile, deltaTime);

            Vector2 target = GetTarget(subject, visibleHeight);
            smoothed.x = Mathf.SmoothDamp(smoothed.x, target.x, ref centerVelocity.x, profile.horizontalSmoothTime, Mathf.Infinity, deltaTime);
            smoothed.y = Mathf.SmoothDamp(smoothed.y, target.y, ref centerVelocity.y, profile.verticalSmoothTime, Mathf.Infinity, deltaTime);

            center = KeepSubjectInView(subject, smoothed, visibleHeight * 0.5f, visibleHalfWidth);
        }

        private float GetVisibleHeight(float fieldOfView)
        {
            return 2f * distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        private Vector2 GetTarget(SubjectState subject, float visibleHeight)
        {
            return new Vector2(
                subject.FeetPosition.x + look.Offset + zoneOffset.x,
                vertical.ReferenceHeight + vertical.FallLook + profile.feetHeightOffset * visibleHeight + zoneOffset.y);
        }

        private void BlendZone(ZoneSettings zone, float deltaTime)
        {
            float time = profile.zoneTransitionTime;
            distance = Mathf.SmoothDamp(distance, zone.Distance, ref distanceVelocity, time, Mathf.Infinity, deltaTime);
            zoneOffset = Vector2.SmoothDamp(zoneOffset, zone.Offset, ref zoneOffsetVelocity, time, Mathf.Infinity, deltaTime);
            lookScale = Mathf.SmoothDamp(lookScale, zone.LookAheadScale, ref lookScaleVelocity, time, Mathf.Infinity, deltaTime);
        }

        // Bends the offset between the subject and the smoothed view centre, so the whole body stays inside the safety margin.
        // The bend starts gently before the margin, so the camera never stops the subject with a knock.
        private Vector2 KeepSubjectInView(SubjectState subject, Vector2 wanted, float halfHeight, float halfWidth)
        {
            Vector2 body = subject.Center;
            float limitX = halfWidth * profile.safeHalfWidth - subject.Size.x * 0.5f;
            float limitY = halfHeight * profile.safeHalfHeight - subject.Size.y * 0.5f;

            return new Vector2(
                body.x - SoftLimit.Apply(body.x - wanted.x, limitX, profile.safeSoftness),
                body.y - SoftLimit.Apply(body.y - wanted.y, limitY, profile.safeSoftness));
        }
    }
}
