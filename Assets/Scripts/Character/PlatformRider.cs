using UnityEngine;

namespace ProjectSplit.Character
{
    // Lets a character follow the moving platform it stands on and keeps it out of the platforms that run into it.
    // A platform only moves after the physics step, so everything here works on the position the platform is planned
    // to have at the end of the step. The class moves the position it is given and never touches the velocity:
    // the motor decides what the speed of a platform means.
    public class PlatformRider
    {
        private const int OverlapBufferSize = 8;
        private const float MinimumMove = 0.00001f;
        private const float PenetrationTolerance = 0.002f;

        // A push whose direction is steeper than this, up or down, is not made by a platform that is too fast to stand on.
        private const float VerticalPassThrough = 0.7f;

        // A platform made of several colliders can be entered across the seam between two of them, and pushing out of one
        // collider then pushes into the next. The character is moved along one axis, in steps, until it is free of all of them.
        private const float EscapeStep = 0.05f;
        private const float MaxEscapeDistance = 4f;

        // How far from the character a platform is still looked at. It must be more than a platform moves in one step.
        private const float SearchMargin = 0.5f;

        private static readonly Vector2[] NudgeDirections = { Vector2.up, Vector2.left, Vector2.right, Vector2.down };

        private readonly CapsuleCaster caster;
        private readonly CapsuleCollider capsule;
        private readonly Collider[] scratch = new Collider[OverlapBufferSize];
        private readonly Collider[] platformColliders = new Collider[OverlapBufferSize];
        private readonly KinematicPlatform[] platforms = new KinematicPlatform[OverlapBufferSize];

        private Collider lastCollider;
        private KinematicPlatform lastPlatform;

        public PlatformRider(CapsuleCaster caster, CapsuleCollider capsule)
        {
            this.caster = caster;
            this.capsule = capsule;
        }

        // The platform the character stands on, or null.
        public KinematicPlatform Current { get; private set; }

        // Upward speed of the platform under the feet. A platform that goes down gives nothing.
        public float UpwardSpeed => Current != null ? Mathf.Max(Current.Velocity.y, 0f) : 0f;

        // Remembers the platform the character stands on. Pass null when it is in the air or on fixed ground.
        public void SetPlatform(KinematicPlatform platform)
        {
            Current = platform;
        }

        // Forgets the platform, for example after a teleport or a jump.
        public void Clear()
        {
            Current = null;
        }

        // Finds the moving platform a collider belongs to, or null.
        public KinematicPlatform FindPlatform(Collider collider)
        {
            if (collider == null)
            {
                return null;
            }

            if (collider != lastCollider)
            {
                lastCollider = collider;
                lastPlatform = collider.GetComponentInParent<KinematicPlatform>();
            }

            return lastPlatform;
        }

        // Moves the character by what a platform moves in this step. Walls and ceilings can stop the move.
        public void Carry(ref Vector3 position, KinematicPlatform platform, float skinWidth)
        {
            if (platform == null)
            {
                return;
            }

            Vector2 delta = platform.DeltaAt(position);

            if (Mathf.Abs(delta.x) > MinimumMove)
            {
                caster.CastMove(ref position, new Vector2(delta.x, 0f), skinWidth, out _, platform.Body);
            }

            if (Mathf.Abs(delta.y) > MinimumMove)
            {
                caster.CastMove(ref position, new Vector2(0f, delta.y), skinWidth, out _, platform.Body);
            }
        }

        // Pushes the character out of the platforms that are about to overlap it. When something in the way stops
        // the push, the character is nudged by a small distance. Returns false when it could not be freed.
        public bool Resolve(ref Vector3 position, MovementParams parameters)
        {
            int count = CollectPlatforms(position);
            if (count == 0)
            {
                return true;
            }

            Vector3 start = position;
            if (PushOut(ref position, parameters.skinWidth, count) && !IsPenetrating(position, count))
            {
                return true;
            }

            Vector3 pushed = position;
            position = start;
            if (HasSeveralCollidersOnOnePlatform(count) && TryEscapeAlongAxis(ref position, parameters.skinWidth))
            {
                return true;
            }

            position = pushed;
            return TryNudge(ref position, parameters.squeezeNudgeDistance, count);
        }

        private bool HasSeveralCollidersOnOnePlatform(int count)
        {
            for (int i = 1; i < count; i++)
            {
                if (platforms[i] == platforms[0])
                {
                    return true;
                }
            }

            return false;
        }

        // Finds the shortest way out along up, down, left or right that leaves the character free of every collider
        // of the platforms, stopping at fixed ground on the way. Returns false when there is none within the limit.
        private bool TryEscapeAlongAxis(ref Vector3 position, float skinWidth)
        {
            float bestDistance = float.MaxValue;
            Vector3 bestPosition = position;

            foreach (Vector2 direction in NudgeDirections)
            {
                for (float distance = EscapeStep; distance <= MaxEscapeDistance && distance < bestDistance; distance += EscapeStep)
                {
                    Vector3 candidate = position + (Vector3)(direction * (distance + skinWidth));
                    EscapeState state = CheckEscape(candidate);

                    if (state == EscapeState.Blocked)
                    {
                        break;
                    }

                    if (state == EscapeState.Free)
                    {
                        bestDistance = distance;
                        bestPosition = candidate;
                        break;
                    }
                }
            }

            if (bestDistance == float.MaxValue)
            {
                return false;
            }

            position = bestPosition;
            return true;
        }

        private enum EscapeState
        {
            Free,
            InsidePlatform,
            Blocked
        }

        // Looks at everything the character would overlap at a position, not only what it overlapped before.
        private EscapeState CheckEscape(Vector3 position)
        {
            int found = caster.FindOverlaps(position, scratch);
            bool inside = false;

            for (int i = 0; i < found; i++)
            {
                KinematicPlatform platform = scratch[i].GetComponentInParent<KinematicPlatform>();
                if (platform == null)
                {
                    return EscapeState.Blocked;
                }

                inside |= TryGetPenetration(position, scratch[i], platform, out _, out _);
            }

            return inside ? EscapeState.InsidePlatform : EscapeState.Free;
        }

        private int CollectPlatforms(Vector3 position)
        {
            int found = caster.FindOverlaps(position, scratch, SearchMargin);
            int count = 0;

            for (int i = 0; i < found; i++)
            {
                KinematicPlatform platform = scratch[i].GetComponentInParent<KinematicPlatform>();
                if (platform != null)
                {
                    platformColliders[count] = scratch[i];
                    platforms[count] = platform;
                    count++;
                }
            }

            return count;
        }

        // Returns false when something stopped a push.
        private bool PushOut(ref Vector3 position, float skinWidth, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryGetPenetration(position, i, out Vector2 direction, out float distance))
                {
                    continue;
                }

                // A cast that starts inside a collider reports it at distance 0, so the platform that pushes is ignored.
                if (caster.CastMove(ref position, direction * (distance + skinWidth), skinWidth, out _, platforms[i].Body))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsPenetrating(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (TryGetPenetration(position, i, out _, out _))
                {
                    return true;
                }
            }

            return false;
        }

        // Tries a small move up, left, right and down. The first one that leaves the character free is kept.
        private bool TryNudge(ref Vector3 position, float distance, int count)
        {
            if (distance <= 0f)
            {
                return false;
            }

            foreach (Vector2 direction in NudgeDirections)
            {
                Vector3 candidate = position + (Vector3)(direction * distance);
                if (!TouchesFixedGround(candidate) && !IsPenetrating(candidate, count))
                {
                    position = candidate;
                    return true;
                }
            }

            return false;
        }

        // True when something that is not a moving platform overlaps the character.
        private bool TouchesFixedGround(Vector3 position)
        {
            int found = caster.FindOverlaps(position, scratch);

            for (int i = 0; i < found; i++)
            {
                if (scratch[i].GetComponentInParent<KinematicPlatform>() == null)
                {
                    return true;
                }
            }

            return false;
        }

        // Finds the shortest way out of a platform collider, flattened to the X/Y plane,
        // with the platform at the position it will have at the end of the step.
        private bool TryGetPenetration(Vector3 position, int index, out Vector2 direction, out float distance)
        {
            return TryGetPenetration(position, platformColliders[index], platforms[index], out direction, out distance);
        }

        private bool TryGetPenetration(Vector3 position, Collider other, KinematicPlatform platform, out Vector2 direction, out float distance)
        {
            direction = Vector2.zero;
            distance = 0f;

            // A collider on a child keeps its place relative to the platform, turned with it.
            Quaternion plannedRotation = platform.PlannedRotation;
            Vector3 offset = Quaternion.Inverse(platform.transform.rotation) * (other.transform.position - platform.transform.position);
            Vector3 turned = plannedRotation * offset;
            Vector2 planned = platform.PlannedPosition;
            var otherPosition = new Vector3(planned.x + turned.x, planned.y + turned.y, other.transform.position.z);
            Quaternion otherRotation = plannedRotation * (Quaternion.Inverse(platform.transform.rotation) * other.transform.rotation);

            if (!Physics.ComputePenetration(
                    capsule, position, capsule.transform.rotation,
                    other, otherPosition, otherRotation,
                    out Vector3 escape, out float escapeDistance))
            {
                return false;
            }

            Vector2 flat = escape;
            if (flat.sqrMagnitude < MinimumMove || escapeDistance < PenetrationTolerance)
            {
                return false;
            }

            direction = flat.normalized;

            // A platform that is too fast to stand on never lifts or lowers a character: it passes through it
            // vertically, so it gives no free height. Running into the side of the character still pushes it.
            if (!platform.CarriesCharacters && Mathf.Abs(direction.y) > VerticalPassThrough)
            {
                direction = Vector2.zero;
                return false;
            }

            distance = escapeDistance;
            return true;
        }
    }
}
