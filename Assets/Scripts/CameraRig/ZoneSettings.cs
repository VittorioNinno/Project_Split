using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // The framing a zone asks for.
    public readonly struct ZoneSettings
    {
        public ZoneSettings(float distance, Vector2 offset, float lookAheadScale)
        {
            Distance = distance;
            Offset = offset;
            LookAheadScale = lookAheadScale;
        }

        // Distance of the camera from the plane of the character.
        public float Distance { get; }

        // Shift of the camera centre, in world units.
        public Vector2 Offset { get; }

        // Multiplies the look ahead. Zero keeps the framing fixed on the zone.
        public float LookAheadScale { get; }
    }
}
