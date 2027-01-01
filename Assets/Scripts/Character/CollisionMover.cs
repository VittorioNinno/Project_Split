using UnityEngine;

namespace ProjectSplit.Character
{
    // Moves the character capsule through the level and reports what it ran into.
    // It never changes the character velocity: the caller decides what a hit means.
    public class CollisionMover
    {
        private const int MaxSlideIterations = 3;

        private readonly CapsuleCaster caster;

        public CollisionMover(CapsuleCaster caster)
        {
            this.caster = caster;
        }

        // Moves sideways, following the ground surface. Returns true when a wall stopped the move.
        // A move that breaks barriers goes through the ones it hits, without slowing down.
        public bool MoveHorizontally(ref Vector3 position, float distance, bool grounded, Vector2 groundNormal, MovementParams parameters, bool breaksBarriers = false)
        {
            Vector2 move = new Vector2(distance, 0f);

            // On the ground the move follows the surface so slopes keep a steady speed.
            if (grounded)
            {
                move = new Vector2(groundNormal.y, -groundNormal.x) * distance;
            }

            for (int i = 0; i < MaxSlideIterations; i++)
            {
                float length = move.magnitude;
                if (length < 0.0001f)
                {
                    return false;
                }

                if (!caster.CastMove(ref position, move, parameters.skinWidth, out RaycastHit hit))
                {
                    return false;
                }

                Vector2 normal = ((Vector2)hit.normal).normalized;
                float moved = Mathf.Max(hit.distance - parameters.skinWidth, 0f);
                Vector2 remaining = move / length * Mathf.Max(length - moved, 0f);

                if (breaksBarriers && TryBreakBarrier(hit))
                {
                    move = remaining;
                    i--;
                    continue;
                }

                if (!grounded || normal.y < parameters.MinGroundNormalY)
                {
                    return true;
                }

                // Walkable surface: keep going along it.
                move = remaining - Vector2.Dot(remaining, normal) * normal;
            }

            return false;
        }

        private static bool TryBreakBarrier(RaycastHit hit)
        {
            if (!hit.collider.TryGetComponent(out BreakableBarrier barrier) || barrier.IsBroken)
            {
                return false;
            }

            barrier.Break();
            return true;
        }

        // Moves up or down. Returns true when something stopped the move.
        public bool MoveVertically(ref Vector3 position, float distance, MovementParams parameters)
        {
            if (Mathf.Abs(distance) < 0.0001f)
            {
                return false;
            }

            Vector2 move = new Vector2(0f, distance);
            if (!caster.CastMove(ref position, move, parameters.skinWidth, out RaycastHit hit))
            {
                return false;
            }

            Vector2 normal = ((Vector2)hit.normal).normalized;

            // Landing on a surface too steep to stand on: slide down along it.
            if (distance < 0f && normal.y < parameters.MinGroundNormalY)
            {
                SlideDown(ref position, normal, hit.distance, distance, parameters);
            }

            return true;
        }

        // Looks for walkable ground below and snaps the position to it.
        public bool TryFindGround(ref Vector3 position, bool wasGrounded, MovementParams parameters, out Vector2 normal, out Collider ground)
        {
            float probe = parameters.skinWidth + (wasGrounded ? parameters.groundSnapDistance : parameters.groundCheckDistance);
            normal = Vector2.up;
            ground = null;

            if (!caster.Cast(position, Vector2.down, probe, out RaycastHit hit))
            {
                return false;
            }

            normal = ((Vector2)hit.normal).normalized;
            if (normal.y < parameters.MinGroundNormalY)
            {
                return false;
            }

            position.y -= Mathf.Max(hit.distance - parameters.skinWidth, 0f);
            ground = hit.collider;
            return true;
        }

        // Returns the distance from the capsule to the ground below, or infinity when there is none within maxDistance.
        public float GetDistanceToGround(Vector3 position, float maxDistance, float skinWidth)
        {
            if (!caster.Cast(position, Vector2.down, maxDistance + skinWidth, out RaycastHit hit))
            {
                return float.PositiveInfinity;
            }

            return Mathf.Max(hit.distance - skinWidth, 0f);
        }

        // Looks for a wall beside the capsule. Returns -1 for the left, +1 for the right, 0 for none, and the wall found.
        // Only nearly vertical surfaces count. When both sides have a wall, the preferred side wins.
        public int FindWallSide(Vector3 position, float distance, float maxWallAngle, int preferredSide, out Collider wall)
        {
            bool left = IsWall(position, Vector2.left, distance, maxWallAngle, out Collider leftWall);
            bool right = IsWall(position, Vector2.right, distance, maxWallAngle, out Collider rightWall);

            if (left && right)
            {
                wall = preferredSide < 0 ? leftWall : rightWall;
                return preferredSide < 0 ? -1 : 1;
            }

            wall = left ? leftWall : (right ? rightWall : null);
            return left ? -1 : (right ? 1 : 0);
        }

        private bool IsWall(Vector3 position, Vector2 direction, float distance, float maxWallAngle, out Collider wall)
        {
            wall = null;
            if (!caster.Cast(position, direction, distance, out RaycastHit hit))
            {
                return false;
            }

            wall = hit.collider;

            return Mathf.Abs(hit.normal.y) <= Mathf.Sin(maxWallAngle * Mathf.Deg2Rad);
        }

        private void SlideDown(ref Vector3 position, Vector2 normal, float hitDistance, float distance, MovementParams parameters)
        {
            float moved = Mathf.Max(hitDistance - parameters.skinWidth, 0f);
            float remaining = Mathf.Max(Mathf.Abs(distance) - moved, 0f);
            if (remaining <= 0.0001f)
            {
                return;
            }

            Vector2 slide = new Vector2(normal.y, -normal.x);
            if (slide.y > 0f)
            {
                slide = -slide;
            }

            caster.CastMove(ref position, slide * remaining, parameters.skinWidth, out _);
        }
    }
}
