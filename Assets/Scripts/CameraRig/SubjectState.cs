using UnityEngine;

namespace ProjectSplit.CameraRig
{
    // What the camera needs to know about the character it frames. It is the only way the camera sees its target.
    public readonly struct SubjectState
    {
        public SubjectState(Vector3 feetPosition, Vector2 size, Vector2 velocity, bool isGrounded)
        {
            FeetPosition = feetPosition;
            Size = size;
            Velocity = velocity;
            IsGrounded = isGrounded;
        }

        // Middle of the lowest point of the body.
        public Vector3 FeetPosition { get; }

        // Width and height of the body.
        public Vector2 Size { get; }

        // Speed in the world, platform included.
        public Vector2 Velocity { get; }

        public bool IsGrounded { get; }

        // Middle of the body.
        public Vector2 Center => new Vector2(FeetPosition.x, FeetPosition.y + Size.y * 0.5f);
    }
}
