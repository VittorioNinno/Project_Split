using System;
using UnityEngine;

namespace ProjectSplit.Character
{
    // How the pieces of a fragmented structure are scattered. The scatter is repeatable: the same seed and the same surroundings
    // always give the same result. Pieces are scattered in the X/Y plane and moved out of the play plane along Z.
    [Serializable]
    public class ScatterSettings
    {
        [Tooltip("Decides where the pieces go in the chaos. The same seed always gives the same scatter.")]
        public int seed = 1;

        [Tooltip("How far a piece can go from its place in the X/Y plane, in units.")]
        public Vector2 spread = new Vector2(4f, 3f);

        [Tooltip("The largest turn of a piece around each axis, in degrees.")]
        [Range(0f, 180f)] public float maxRotation = 90f;

        [Tooltip("Farthest a piece may go from its place in the X/Y plane, in units.")]
        [Min(0.1f)] public float maxPlaneDistance = 5f;

        [Tooltip("How far pieces out of the play plane may cross each other, in units. Crossing the scenery or the characters is never allowed.")]
        [Min(0f)] public float pieceOverlap = 0.3f;

        [Tooltip("Share of the half size of the camera view kept free at the edges. Every piece must be in view with this margin.")]
        [Range(0f, 0.5f)] public float frameMargin = 0.03f;

        [Tooltip("How many times the spread in X/Y may grow when the pieces do not fit within the depth limits.")]
        [Min(1f)] public float maxSpreadGrowth = 3f;

        [Header("Depth")]
        [Tooltip("Share of the pieces that float behind the play plane. The others float in front of it. When the pieces in front do not fit, more of them go behind.")]
        [Range(0f, 1f)] public float behindShare = 0.8f;

        [Tooltip("Share of the reassembly spent sliding along Z into place. The pieces first align in X/Y and rotation, then slide.")]
        [Range(0.05f, 0.95f)] public float slideShare = 0.4f;

        [Tooltip("Height of the tallest character, in units. Pieces in front of the play plane stay this far above the structure, or below it.")]
        [Min(0.1f)] public float characterHeight = 2.6f;

        [Tooltip("Largest distance of a piece from the play plane behind it, in units.")]
        [Min(0.1f)] public float maxDepthBehind = 7f;

        [Tooltip("Largest distance of a piece from the play plane in front of it, in units.")]
        [Min(0.1f)] public float maxDepthFront = 3f;

        [Tooltip("Closest a piece in front of the play plane may be to the camera, in units. The camera distances of the zones around the structure are used.")]
        [Min(0f)] public float cameraClearance = 5f;

        [Tooltip("Half of the depth of the widest character, in units. No piece comes closer than this to the play plane.")]
        [Min(0f)] public float characterHalfDepth = 0.7f;

        [Tooltip("Extra free space kept between pieces, and around scenery, while they move, in units.")]
        [Min(0f)] public float margin = 0.2f;
    }
}
