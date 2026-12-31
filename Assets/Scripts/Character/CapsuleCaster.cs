using UnityEngine;

namespace ProjectSplit.Character
{
    // Casts the character capsule through the scene and ignores the character itself.
    public class CapsuleCaster
    {
        private const int HitBufferSize = 16;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];
        private readonly Collider[] overlapBuffer = new Collider[HitBufferSize];
        private readonly Rigidbody body;
        private readonly CapsuleCollider capsule;

        public CapsuleCaster(Rigidbody body, CapsuleCollider capsule)
        {
            this.body = body;
            this.capsule = capsule;
        }

        // Layers the capsule collides with.
        public LayerMask CollisionMask { get; set; } = ~0;

        // Returns the world space points and radius of a capsule collider placed at a position.
        public static void GetCapsulePoints(CapsuleCollider capsule, Vector3 position, out Vector3 bottom, out Vector3 top, out float radius)
        {
            Vector3 scale = capsule.transform.lossyScale;
            radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float height = Mathf.Max(capsule.height * Mathf.Abs(scale.y), radius * 2f);
            float halfSegment = height * 0.5f - radius;

            Vector3 center = position + Vector3.Scale(capsule.center, scale);
            bottom = center + Vector3.down * halfSegment;
            top = center + Vector3.up * halfSegment;
        }

        // Returns the points of a capsule of the given size, centered on a position.
        public static void GetCapsulePoints(Vector3 position, float radius, float height, out Vector3 bottom, out Vector3 top)
        {
            float halfSegment = Mathf.Max(height * 0.5f - radius, 0f);
            bottom = position + Vector3.down * halfSegment;
            top = position + Vector3.up * halfSegment;
        }

        // Returns true when a capsule of the given size, centered on a position, touches anything but this character.
        public bool Overlaps(Vector3 position, float radius, float height)
        {
            GetCapsulePoints(position, radius, height, out Vector3 bottom, out Vector3 top);

            int count = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                radius,
                overlapBuffer,
                CollisionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (overlapBuffer[i].attachedRigidbody != body)
                {
                    return true;
                }
            }

            return false;
        }

        // Casts the capsule and returns the nearest hit that is not this character.
        public bool Cast(Vector3 position, Vector2 direction, float distance, out RaycastHit nearest)
        {
            GetCapsulePoints(capsule, position, out Vector3 bottom, out Vector3 top, out float radius);

            int count = Physics.CapsuleCastNonAlloc(
                bottom,
                top,
                radius,
                direction,
                hitBuffer,
                distance,
                CollisionMask,
                QueryTriggerInteraction.Ignore);

            nearest = default;
            bool found = false;
            float best = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = hitBuffer[i];
                if (candidate.collider.attachedRigidbody == body)
                {
                    continue;
                }

                if (candidate.distance < best)
                {
                    best = candidate.distance;
                    nearest = candidate;
                    found = true;
                }
            }

            return found;
        }

        // Moves the position along the move vector until the first hit, leaving a skin gap.
        public bool CastMove(ref Vector3 position, Vector2 move, float skinWidth, out RaycastHit hit)
        {
            float length = move.magnitude;
            Vector2 direction = move / length;

            if (!Cast(position, direction, length + skinWidth, out hit))
            {
                position += (Vector3)move;
                return false;
            }

            float moved = Mathf.Max(hit.distance - skinWidth, 0f);
            position += (Vector3)(direction * moved);
            return true;
        }
    }
}
