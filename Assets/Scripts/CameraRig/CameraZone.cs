using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // An area that changes how far the side camera stands and where it looks while the character is inside it.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Camera/Camera Zone")]
    public class CameraZone : MonoBehaviour
    {
        [Header("Area")]
        [Tooltip("Middle of the area, relative to this object.")]
        [SerializeField] private Vector2 center = Vector2.zero;

        [Tooltip("Width and height of the area, in world units.")]
        [SerializeField] private Vector2 size = new Vector2(20f, 20f);

        [Tooltip("When zones overlap, the one with the highest priority applies. With equal priority the smaller one wins.")]
        [SerializeField] private int priority;

        [Header("Framing")]
        [Tooltip("Distance of the camera from the character while inside the zone.")]
        [Min(2f)]
        [SerializeField] private float distance = 20f;

        [Tooltip("Shift of the view, in world units. Use it to show more of one side.")]
        [SerializeField] private Vector2 offset = Vector2.zero;

        [Tooltip("How much of the normal look ahead is kept. Zero keeps the framing fixed on the zone.")]
        [Range(0f, 1f)]
        [SerializeField] private float lookAheadScale = 0.5f;

        // Area of the zone in the world, on the X/Y plane.
        public Rect Area
        {
            get
            {
                Vector2 middle = (Vector2)transform.position + center;
                return new Rect(middle - size * 0.5f, size);
            }
        }

        public int Priority => priority;

        public ZoneSettings Settings => new ZoneSettings(distance, offset, lookAheadScale);

        public bool Contains(Vector2 point)
        {
            return Area.Contains(point);
        }

        private void OnValidate()
        {
            size = Vector2.Max(size, Vector2.one);
        }
    }
}
