using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // Every value that shapes the side camera. Lengths marked as heights are fractions of the visible height,
    // so the framing stays the same at any distance and any screen shape.
    [CreateAssetMenu(fileName = "SideCameraProfile", menuName = "Project Split/Side Camera Profile")]
    public class SideCameraProfile : ScriptableObject
    {
        [Header("Framing")]
        [Tooltip("Distance from the character when no zone applies.")]
        [Min(2f)] public float baseDistance = 14f;

        [Tooltip("How far the camera centre sits above the feet, as a fraction of the visible height.")]
        [Range(0f, 0.4f)] public float feetHeightOffset = 0.12f;

        [Header("Horizontal look")]
        [Tooltip("Extra space shown in the direction of movement, as a fraction of the visible height.")]
        [Min(0f)] public float lookAheadHeights = 0.5f;

        [Tooltip("Share of the look ahead kept while standing still, facing the last direction.")]
        [Range(0f, 1f)] public float idleLookFraction = 0.4f;

        [Tooltip("Speed, in units per second, that gives the full look ahead.")]
        [Min(0.1f)] public float lookAheadSpeed = 8f;

        [Tooltip("Seconds the opposite direction must be held before the look ahead turns around.")]
        [Min(0f)] public float turnDelay = 0.12f;

        [Tooltip("Seconds the look ahead takes to move to the other side.")]
        [Min(0.01f)] public float lookSmoothTime = 0.6f;

        [Tooltip("Seconds the camera takes to catch up horizontally.")]
        [Min(0.01f)] public float horizontalSmoothTime = 0.2f;

        [Header("Vertical follow")]
        [Tooltip("How far above the reference height the feet can go before the camera follows, as a fraction of the visible height.")]
        [Min(0f)] public float bandAboveHeights = 0.35f;

        [Tooltip("How far below the reference height the feet can go before the camera follows, as a fraction of the visible height.")]
        [Min(0f)] public float bandBelowHeights = 0.15f;

        [Tooltip("On the ground, the feet must move this many units to make the camera follow. Small sways of a platform stay below it.")]
        [Min(0f)] public float groundTolerance = 0.8f;

        [Tooltip("Seconds the camera takes to catch up vertically.")]
        [Min(0.01f)] public float verticalSmoothTime = 0.3f;

        [Header("Falling")]
        [Tooltip("Extra space shown below while falling at full speed, as a fraction of the visible height.")]
        [Min(0f)] public float fallLookHeights = 0.3f;

        [Tooltip("How far the character must have fallen from its highest point before the camera looks down, as a fraction of the visible height. Ordinary jumps stay below it.")]
        [Min(0f)] public float fallLookStartHeights = 0.35f;

        [Tooltip("Fall distance that gives the full look down, as a fraction of the visible height.")]
        [Min(0.01f)] public float fallLookFullHeights = 0.7f;

        [Tooltip("Fall speed at which the camera starts to look down.")]
        [Min(0f)] public float fallLookStartSpeed = 6f;

        [Tooltip("Fall speed that gives the full look down.")]
        [Min(0.1f)] public float fallLookFullSpeed = 20f;

        [Tooltip("Seconds the look down takes to change.")]
        [Min(0.01f)] public float fallLookSmoothTime = 0.25f;

        [Header("Safety margin")]
        [Tooltip("Furthest the character can be from the centre horizontally, as a fraction of half the view width.")]
        [Range(0.3f, 0.95f)] public float safeHalfWidth = 0.7f;

        [Tooltip("Furthest the character can be from the centre vertically, as a fraction of half the view height.")]
        [Range(0.3f, 0.95f)] public float safeHalfHeight = 0.92f;

        [Tooltip("Share of the margin in which the camera starts to hold the character back. Higher values are gentler.")]
        [Range(0.05f, 1f)] public float safeSoftness = 0.3f;

        [Header("Zones")]
        [Tooltip("Seconds the camera takes to change distance and framing when the character enters or leaves a zone.")]
        [Min(0.01f)] public float zoneTransitionTime = 0.8f;

        // The framing used outside every zone.
        public ZoneSettings DefaultZone => new ZoneSettings(baseDistance, Vector2.zero, 1f);

        // The longest smoothing time, reported to Cinemachine.
        public float LongestSmoothTime => Mathf.Max(horizontalSmoothTime, verticalSmoothTime, lookSmoothTime, zoneTransitionTime);
    }
}
