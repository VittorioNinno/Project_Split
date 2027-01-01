using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // Works out the scattered poses of the pieces of a structure. The same seed always gives the same result.
    public static class FragmentScatter
    {
        // Every piece moves and turns by at least this share of the largest value, so no piece stays in place.
        private const float MinimumShare = 0.4f;

        // Gives every piece a scattered pose around its ordered pose.
        // The spread is how far a piece can go along each axis, and the rotation is the largest turn in degrees around each axis.
        public static void Generate(IList<FragmentPiece> pieces, int seed, Vector3 spread, float maxRotation)
        {
            var random = new System.Random(seed);

            foreach (FragmentPiece piece in pieces)
            {
                Vector3 direction = RandomDirection(random);
                float share = Mathf.Lerp(MinimumShare, 1f, (float)random.NextDouble());
                piece.scatteredPosition = piece.orderedPosition + Vector3.Scale(direction, spread) * share;

                Vector3 turn = new Vector3(RandomTurn(random), RandomTurn(random), RandomTurn(random)) * maxRotation;
                piece.scatteredRotation = piece.orderedRotation * Quaternion.Euler(turn);
            }
        }

        private static Vector3 RandomDirection(System.Random random)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float depth = (float)(random.NextDouble() * 2.0 - 1.0);
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), depth);
        }

        // A signed value with a magnitude between the minimum share and 1.
        private static float RandomTurn(System.Random random)
        {
            float magnitude = Mathf.Lerp(MinimumShare, 1f, (float)random.NextDouble());
            return random.NextDouble() < 0.5 ? -magnitude : magnitude;
        }
    }
}
