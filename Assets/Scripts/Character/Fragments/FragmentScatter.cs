using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Works out the scattered poses of the pieces of a structure. The same seed and surroundings always give the same result.
    // The pieces are spread in the X/Y plane and then pushed along Z, behind or in front of the play plane, until they stay out of
    // the way of the characters, of each other and of the scenery during the whole movement, even while they float.
    public static class FragmentScatter
    {
        // Every piece moves and turns by at least this share of the largest value, so no piece stays in place.
        private const float MinimumShare = 0.4f;

        private const float DepthStep = 0.25f;
        private const int Attempts = 64;
        private const float SpreadGrowthStep = 1.25f;
        private const float SceneryRampStart = 0.2f;
        private const int Samples = 16;
        private const float OverlapTolerance = 1e-3f;

        // Gives every piece a scattered pose around its ordered pose. Returns false when some piece does not fit within the depth limits,
        // even after the spread in X/Y grew as much as allowed.
        // The floating is how far a piece drifts and shakes around its pose. The obstacles are the boxes of the scenery around
        // the structure, relative to the structure. The camera distance is the nearest distance of the camera from the play plane.
        public static bool Generate(IList<FragmentPiece> pieces, ScatterSettings settings, float floating, ScatterSurroundings surroundings)
        {
            int wantedInFront = pieces.Count - Mathf.RoundToInt(pieces.Count * settings.behindShare);

            // The spread grows first. Only when even the widest spread does not make room, one more piece goes behind.
            for (int inFront = wantedInFront; inFront >= 0; inFront--)
            {
                float growth = 1f;

                while (true)
                {
                    if (Place(pieces, settings, growth, floating, surroundings, inFront))
                    {
                        return true;
                    }

                    if (growth >= settings.maxSpreadGrowth)
                    {
                        break;
                    }

                    growth = Mathf.Min(growth * SpreadGrowthStep, settings.maxSpreadGrowth);
                }
            }

            Place(pieces, settings, settings.maxSpreadGrowth, floating, surroundings, wantedInFront);
            return false;
        }

        // The pieces that do not fit with the poses they have now: out of the depth limits, on the play plane, too near the camera,
        // or crossing the scenery or another piece while they align and float.
        public static List<int> FindMisfits(IList<FragmentPiece> pieces, ScatterSettings settings, float floating, ScatterSurroundings surroundings)
        {
            var misfits = new List<int>();
            var placed = new List<Bounds[]>();

            for (int i = 0; i < pieces.Count; i++)
            {
                FragmentPiece piece = pieces[i];
                GetBox(piece, out Vector3 localCenter, out Vector3 size);
                float side = piece.scatteredPosition.z < 0f ? -1f : 1f;

                var swept = new Bounds[Samples];
                Sweep(piece, piece.scatteredPosition, piece.scatteredRotation, piece.scatteredPosition.z, localCenter, size, settings, floating, swept);

                bool inside = Mathf.Abs(piece.scatteredPosition.z) <= MaxDepthOf(side, settings) + OverlapTolerance
                    && ((Vector2)piece.scatteredPosition - (Vector2)piece.orderedPosition).magnitude <= settings.maxPlaneDistance + OverlapTolerance;
                if (!inside || !IsClear(swept, side, settings, floating, surroundings, placed))
                {
                    misfits.Add(i);
                }

                placed.Add(swept);
            }

            return misfits;
        }

        private static bool Place(IList<FragmentPiece> pieces, ScatterSettings settings, float growth, float floating, ScatterSurroundings surroundings, int inFront)
        {
            var random = new System.Random(settings.seed);
            Vector2 spread = settings.spread * growth;
            Bounds shape = OrderedShape(pieces);
            bool[] behind = ChooseBehind(pieces, inFront, settings, floating, shape, surroundings.obstacles, random);
            var placed = new List<Bounds[]>();
            bool allFit = true;

            for (int i = 0; i < pieces.Count; i++)
            {
                FragmentPiece piece = pieces[i];
                GetBox(piece, out Vector3 localCenter, out Vector3 size);
                float side = behind[i] ? -1f : 1f;
                float maxDepth = MaxDepthOf(side, settings);
                Bounds orderedBox = BoundsAt(piece.orderedPosition, piece.orderedRotation, localCenter, size);

                // Several random poses are tried and the one that needs the least depth is kept, so pieces do not cross each other.
                float bestDepth = float.MaxValue;
                Vector2 bestPlanePosition = default;
                Quaternion bestRotation = piece.orderedRotation;
                Bounds[] bestSwept = null;
                Vector2 firstPlanePosition = default;
                Quaternion firstRotation = piece.orderedRotation;

                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    Quaternion rotation = piece.orderedRotation * Quaternion.Euler(RandomTurns(random) * settings.maxRotation);
                    Vector2 position = (Vector2)piece.orderedPosition + Vector2.ClampMagnitude(RandomOffset(random, spread), settings.maxPlaneDistance);

                    if (side > 0f)
                    {
                        position.y = KeepOffTheWalkingLine(position.y, rotation, localCenter, size, shape, settings, floating, surroundings.obstacles, orderedBox);
                    }

                    position = KeepWithinPlaneDistance(position, (Vector2)piece.orderedPosition, settings.maxPlaneDistance);
                    bool tooFar = (position - (Vector2)piece.orderedPosition).magnitude > settings.maxPlaneDistance + OverlapTolerance;

                    if (attempt == 0)
                    {
                        firstPlanePosition = position;
                        firstRotation = rotation;
                    }

                    if (tooFar)
                    {
                        continue;
                    }

                    float depth = FindDepth(piece, position, rotation, side, localCenter, size, settings, floating, surroundings, placed, Mathf.Min(bestDepth, maxDepth), out Bounds[] swept);
                    if (depth < bestDepth)
                    {
                        bestDepth = depth;
                        bestPlanePosition = position;
                        bestRotation = rotation;
                        bestSwept = swept;
                    }
                }

                if (bestSwept == null)
                {
                    // Nothing fits: the first pose is kept at the depth limit, and the structure reports that it does not fit.
                    allFit = false;
                    bestDepth = maxDepth;
                    bestPlanePosition = firstPlanePosition;
                    bestRotation = firstRotation;
                    bestSwept = new Bounds[Samples];
                    Sweep(piece, bestPlanePosition, bestRotation, side * maxDepth, localCenter, size, settings, floating, bestSwept);
                }

                piece.scatteredPosition = new Vector3(bestPlanePosition.x, bestPlanePosition.y, side * bestDepth);
                piece.scatteredRotation = bestRotation;
                placed.Add(bestSwept);
            }

            return allFit;
        }

        private static float MaxDepthOf(float side, ScatterSettings settings)
        {
            return side < 0f ? settings.maxDepthBehind : settings.maxDepthFront;
        }

        // True when the piece, floating in the chaos, reaches into the space of the characters around the play plane.
        public static bool TouchesPlayPlane(FragmentPiece piece, ScatterSettings settings, float floating)
        {
            GetBox(piece, out Vector3 localCenter, out Vector3 size);
            Bounds box = BoundsAt(piece.scatteredPosition, piece.scatteredRotation, localCenter, size);
            box.Expand(floating * 2f);
            return box.min.z < settings.characterHalfDepth - OverlapTolerance && box.max.z > -settings.characterHalfDepth + OverlapTolerance;
        }

        // The box that surrounds a box of a piece at a pose, with the sides along the axes of the structure.
        public static Bounds BoundsAt(Vector3 pivot, Quaternion rotation, Vector3 localCenter, Vector3 size)
        {
            Vector3 half = size * 0.5f;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;

            Vector3 extents = new Vector3(
                Mathf.Abs(right.x) * half.x + Mathf.Abs(up.x) * half.y + Mathf.Abs(forward.x) * half.z,
                Mathf.Abs(right.y) * half.x + Mathf.Abs(up.y) * half.y + Mathf.Abs(forward.y) * half.z,
                Mathf.Abs(right.z) * half.x + Mathf.Abs(up.z) * half.y + Mathf.Abs(forward.z) * half.z);

            return new Bounds(pivot + rotation * localCenter, extents * 2f);
        }

        // True when two boxes cross each other by more than the tolerance on every axis. Boxes that only touch do not overlap.
        public static bool Overlap(Bounds a, Bounds b, float tolerance)
        {
            return a.min.x < b.max.x - tolerance && a.max.x > b.min.x + tolerance
                && a.min.y < b.max.y - tolerance && a.max.y > b.min.y + tolerance
                && a.min.z < b.max.z - tolerance && a.max.z > b.min.z + tolerance;
        }

        private static void GetBox(FragmentPiece piece, out Vector3 localCenter, out Vector3 size)
        {
            if (!piece.TryGetLocalBox(out localCenter, out size))
            {
                localCenter = Vector3.zero;
                size = Vector3.zero;
            }
        }

        // Exactly the given share of the pieces goes behind. The pieces that are easiest to keep off the walking line go in front,
        // that is the ones that need the smallest move to get below the structure or above the heads, then the smallest ones.
        // Pieces that tie are told apart by the seed.
        private static bool[] ChooseBehind(IList<FragmentPiece> pieces, int frontCount, ScatterSettings settings, float floating, Bounds shape, IReadOnlyList<Bounds> obstacles, System.Random random)
        {
            int count = pieces.Count;
            var order = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                order.Add(i);
            }

            for (int i = count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (order[i], order[other]) = (order[other], order[i]);
            }

            var rank = new Dictionary<int, int>();
            var shift = new float[count];
            var radius = new float[count];
            for (int i = 0; i < count; i++)
            {
                rank[order[i]] = i;
                shift[i] = Mathf.Round(WalkingLineShift(pieces[i], shape, settings, floating, obstacles) * 10f) / 10f;
                radius[i] = Radius(pieces[i]);
            }

            order.Sort((a, b) =>
            {
                int byShift = shift[a].CompareTo(shift[b]);
                if (byShift != 0)
                {
                    return byShift;
                }

                int bySize = radius[a].CompareTo(radius[b]);
                return bySize != 0 ? bySize : rank[a].CompareTo(rank[b]);
            });

            var behind = new bool[count];
            for (int i = 0; i < count; i++)
            {
                behind[order[i]] = i >= frontCount;
            }

            return behind;
        }

        // How far a piece has to move up or down from its place to be below the structure or above the heads,
        // or infinity when the scenery is in the way on both sides.
        private static float WalkingLineShift(FragmentPiece piece, Bounds shape, ScatterSettings settings, float floating, IReadOnlyList<Bounds> obstacles)
        {
            GetBox(piece, out Vector3 localCenter, out Vector3 size);
            Bounds box = BoundsAt(piece.orderedPosition, piece.orderedRotation, localCenter, size);
            GetWalkingLine(box, shape, settings, floating, obstacles, out float highestBelow, out float lowestAbove, out bool belowFree, out bool aboveFree);
            float center = box.center.y;

            if ((center <= highestBelow && belowFree) || (center >= lowestAbove && aboveFree))
            {
                return 0f;
            }

            float shift = float.PositiveInfinity;
            shift = belowFree ? Mathf.Min(shift, Mathf.Abs(center - highestBelow)) : shift;
            shift = aboveFree ? Mathf.Min(shift, Mathf.Abs(lowestAbove - center)) : shift;
            return shift;
        }

        // The height of the centre of a piece that is just below the structure and the one that is just above the heads.
        // A side is not free when scenery crosses that height right where the piece is.
        private static void GetWalkingLine(Bounds box, Bounds shape, ScatterSettings settings, float floating, IReadOnlyList<Bounds> obstacles,
            out float highestBelow, out float lowestAbove, out bool belowFree, out bool aboveFree)
        {
            float halfHeight = box.extents.y + floating + settings.margin;
            highestBelow = shape.min.y - halfHeight;
            lowestAbove = shape.max.y + settings.characterHeight + halfHeight;
            belowFree = true;
            aboveFree = true;

            if (obstacles == null)
            {
                return;
            }

            foreach (Bounds obstacle in obstacles)
            {
                bool sameColumn = obstacle.min.x < box.max.x - OverlapTolerance && obstacle.max.x > box.min.x + OverlapTolerance;
                if (!sameColumn)
                {
                    continue;
                }

                belowFree &= !(obstacle.min.y < highestBelow + halfHeight && obstacle.max.y > highestBelow - halfHeight);
                aboveFree &= !(obstacle.min.y < lowestAbove + halfHeight && obstacle.max.y > lowestAbove - halfHeight);
            }
        }

        private static float Radius(FragmentPiece piece)
        {
            GetBox(piece, out _, out Vector3 size);
            return Mathf.Round(size.magnitude * 100f) / 100f;
        }

        private static Bounds OrderedShape(IList<FragmentPiece> pieces)
        {
            Bounds shape = default;
            bool any = false;

            foreach (FragmentPiece piece in pieces)
            {
                if (!piece.TryGetLocalBox(out Vector3 localCenter, out Vector3 size))
                {
                    continue;
                }

                Bounds box = BoundsAt(piece.orderedPosition, piece.orderedRotation, localCenter, size);
                if (any)
                {
                    shape.Encapsulate(box);
                }
                else
                {
                    shape = box;
                    any = true;
                }
            }

            return shape;
        }

        // A piece in front of the play plane must never cover a character: it goes below the structure or well above the heads,
        // on the side that the scenery leaves free.
        private static float KeepOffTheWalkingLine(float y, Quaternion rotation, Vector3 localCenter, Vector3 size, Bounds shape, ScatterSettings settings, float floating, IReadOnlyList<Bounds> obstacles, Bounds ordered)
        {
            Bounds box = BoundsAt(new Vector3(0f, y, 0f), rotation, localCenter, size);
            GetWalkingLine(ordered, shape, settings, floating, obstacles, out _, out _, out bool belowFree, out bool aboveFree);

            float halfHeight = box.extents.y + floating + settings.margin;
            float highestBelow = shape.min.y - halfHeight;
            float lowestAbove = shape.max.y + settings.characterHeight + halfHeight;
            float center = box.center.y;

            if ((center <= highestBelow && belowFree) || (center >= lowestAbove && aboveFree))
            {
                return y;
            }

            float toBelow = belowFree ? highestBelow - center : float.PositiveInfinity;
            float toAbove = aboveFree ? lowestAbove - center : float.PositiveInfinity;
            float shift = Mathf.Abs(toBelow) < Mathf.Abs(toAbove) ? toBelow : toAbove;
            return float.IsInfinity(shift) ? y : y + shift;
        }

        // The smallest distance from the play plane at which the piece stays clear during the whole chaos,
        // or float.MaxValue when it needs more than the limit.
        private static float FindDepth(FragmentPiece piece, Vector2 position, Quaternion rotation, float side, Vector3 localCenter, Vector3 size,
            ScatterSettings settings, float floating, ScatterSurroundings surroundings, List<Bounds[]> placed, float limit, out Bounds[] swept)
        {
            swept = new Bounds[Samples];
            float reach = limit;

            for (float depth = 0f; depth <= reach; depth += DepthStep)
            {
                Sweep(piece, position, rotation, side * depth, localCenter, size, settings, floating, swept);

                if (IsClear(swept, side, settings, floating, surroundings, placed))
                {
                    return depth;
                }
            }

            return float.MaxValue;
        }

        // The box of the piece at several moments of the alignment, from the start of the slide to the fully scattered pose.
        // While the piece floats it is larger, by the drift and the margin.
        private static void Sweep(FragmentPiece piece, Vector2 scattered, Quaternion scatteredRotation, float z, Vector3 localCenter, Vector3 size,
            ScatterSettings settings, float floating, Bounds[] swept)
        {
            for (int k = 0; k < Samples; k++)
            {
                float plane = (float)k / (Samples - 1);
                var position = new Vector3(
                    Mathf.Lerp(piece.orderedPosition.x, scattered.x, plane),
                    Mathf.Lerp(piece.orderedPosition.y, scattered.y, plane),
                    z);

                Quaternion rotation = Quaternion.Slerp(piece.orderedRotation, scatteredRotation, plane);
                Bounds box = BoundsAt(position, rotation, localCenter, size);
                box.Expand((floating + settings.margin) * plane * 2f);
                swept[k] = box;
            }
        }

        private static bool IsClear(Bounds[] swept, float side, ScatterSettings settings, float floating, ScatterSurroundings surroundings, List<Bounds[]> placed)
        {
            for (int k = 0; k < swept.Length; k++)
            {
                bool outOfThePlane = side < 0f ? swept[k].max.z <= -settings.characterHalfDepth : swept[k].min.z >= settings.characterHalfDepth;
                bool farFromTheCamera = side < 0f || swept[k].max.z <= surroundings.cameraDistance - settings.cameraClearance;
                if (!outOfThePlane || !farFromTheCamera)
                {
                    return false;
                }

                if (surroundings.obstacles != null)
                {
                    foreach (Bounds obstacle in surroundings.obstacles)
                    {
                        if (Overlap(ForScenery(swept[k], k, settings, floating), obstacle, OverlapTolerance))
                        {
                            return false;
                        }
                    }
                }

                // Pieces may cross each other a little: they are out of the play plane and nobody walks on them.
                foreach (Bounds[] other in placed)
                {
                    if (Overlap(swept[k], other[k], Mathf.Max(settings.pieceOverlap, OverlapTolerance)))
                    {
                        return false;
                    }
                }
            }

            return !surroundings.frame.IsValid || surroundings.frame.Contains(swept[swept.Length - 1], settings.frameMargin);
        }

        // A move up or down that keeps a piece off the walking line counts first: the move along X shrinks to leave room for it.
        // A piece that starts right against the scenery is not blocked by its own floating and margin before it has moved away:
        // near the start of the alignment the box is not enlarged, and the enlargement grows to the full size by the end.
        private static Bounds ForScenery(Bounds box, int sample, ScatterSettings settings, float floating)
        {
            float plane = (float)sample / (Samples - 1);
            float linear = (floating + settings.margin) * plane;
            float ramped = (floating + settings.margin) * Mathf.Clamp01((plane - SceneryRampStart) / (1f - SceneryRampStart));
            box.Expand(-(linear - ramped) * 2f);
            return box;
        }

        private static Vector2 KeepWithinPlaneDistance(Vector2 position, Vector2 ordered, float maxDistance)
        {
            Vector2 offset = position - ordered;
            if (offset.magnitude <= maxDistance || Mathf.Abs(offset.y) >= maxDistance)
            {
                return position;
            }

            float room = Mathf.Sqrt(maxDistance * maxDistance - offset.y * offset.y);
            return ordered + new Vector2(Mathf.Clamp(offset.x, -room, room), offset.y);
        }

        private static Vector2 RandomOffset(System.Random random, Vector2 spread)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float share = Mathf.Lerp(MinimumShare, 1f, (float)random.NextDouble());
            return new Vector2(Mathf.Cos(angle) * spread.x, Mathf.Sin(angle) * spread.y) * share;
        }

        private static Vector3 RandomTurns(System.Random random)
        {
            return new Vector3(RandomTurn(random), RandomTurn(random), RandomTurn(random));
        }

        // A signed value with a magnitude between the minimum share and 1.
        private static float RandomTurn(System.Random random)
        {
            float magnitude = Mathf.Lerp(MinimumShare, 1f, (float)random.NextDouble());
            return random.NextDouble() < 0.5 ? -magnitude : magnitude;
        }
    }
}
