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

        // Returns true when the character capsule at a position touches nothing at all.
        public bool IsFree(Vector3 position)
        {
            GetCapsulePoints(capsule, position, out Vector3 bottom, out Vector3 top, out float radius);
            return FindOverlaps(bottom, top, radius, overlapBuffer) == 0;
        }

        // Fills the buffer with the colliders the character capsule at a position overlaps. Returns how many.
        // The capsule can be made wider to find what is about to touch it.
        public int FindOverlaps(Vector3 position, Collider[] results, float extraRadius = 0f)
        {
            GetCapsulePoints(capsule, position, out Vector3 bottom, out Vector3 top, out float radius);
            return FindOverlaps(bottom, top, radius + extraRadius, results);
        }

        private int FindOverlaps(Vector3 bottom, Vector3 top, float radius, Collider[] results)
        {
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, results, CollisionMask, QueryTriggerInteraction.Ignore);

            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                if (results[i].attachedRigidbody != body)
                {
                    results[kept++] = results[i];
                }
            }

            return kept;
        }

        // Casts the capsule and returns the nearest hit that is not this character or the ignored body.
        public bool Cast(Vector3 position, Vector2 direction, float distance, out RaycastHit nearest, Rigidbody ignoredBody = null)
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
                Rigidbody candidateBody = candidate.collider.attachedRigidbody;
                if (candidateBody == body || (ignoredBody != null && candidateBody == ignoredBody))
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
        public bool CastMove(ref Vector3 position, Vector2 move, float skinWidth, out RaycastHit hit, Rigidbody ignoredBody = null)
        {
            float length = move.magnitude;
            Vector2 direction = move / length;

            if (!Cast(position, direction, length + skinWidth, out hit, ignoredBody))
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
