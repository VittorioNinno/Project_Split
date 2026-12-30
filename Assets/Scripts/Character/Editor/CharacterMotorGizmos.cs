using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectSplit.Character.Editor
{
    // Draws the jump arcs and the collision checks in the Scene view for a selected character.
    public static class CharacterMotorGizmos
    {
        private static Color FullJumpColor => Color.cyan;
        private static Color ShortJumpColor => Color.yellow;
        private static Color SkinColor => new Color(0.6f, 0.6f, 0.6f);
        private static Color GroundCheckColor => Color.red;
        private static Color GroundSnapColor => new Color(1f, 0.55f, 0f);
        private static Color SlopeColor => Color.magenta;

        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawGizmos(CharacterMotor motor, GizmoType gizmoType)
        {
            MovementParams parameters = motor.Parameters;
            if (parameters == null || !motor.TryGetComponent(out CapsuleCollider capsule))
            {
                return;
            }

            Vector3 position = motor.transform.position;
            DrawJumpArc(parameters, position, true, FullJumpColor);
            DrawJumpArc(parameters, position, false, ShortJumpColor);
            DrawCollisionChecks(parameters, capsule, position, motor.IsGrounded);
        }

        // Draws the jump to the right at top speed, and a fainter copy to the left.
        private static void DrawJumpArc(MovementParams parameters, Vector3 origin, bool holdJump, Color color)
        {
            var path = new List<Vector2>();
            JumpTrajectory.Simulate(parameters, holdJump, 1f, Time.fixedDeltaTime, path);

            for (int side = 1; side >= -1; side -= 2)
            {
                Gizmos.color = side > 0 ? color : new Color(color.r, color.g, color.b, 0.35f);
                for (int i = 1; i < path.Count; i++)
                {
                    Gizmos.DrawLine(ToWorld(origin, path[i - 1], side), ToWorld(origin, path[i], side));
                }
            }
        }

        private static Vector3 ToWorld(Vector3 origin, Vector2 point, int side)
        {
            return origin + new Vector3(point.x * side, point.y, 0f);
        }

        private static void DrawCollisionChecks(MovementParams parameters, CapsuleCollider capsule, Vector3 position, bool grounded)
        {
            CapsuleCaster.GetCapsulePoints(capsule, position, out Vector3 bottom, out Vector3 top, out float radius);

            Gizmos.color = grounded ? Color.green : Color.white;
            DrawWireCapsule(bottom, top, radius);

            Gizmos.color = SkinColor;
            Gizmos.DrawWireSphere(bottom, radius + parameters.skinWidth);

            Gizmos.color = GroundCheckColor;
            Gizmos.DrawWireSphere(bottom + Vector3.down * (parameters.skinWidth + parameters.groundCheckDistance), radius);

            Gizmos.color = GroundSnapColor;
            Gizmos.DrawWireSphere(bottom + Vector3.down * (parameters.skinWidth + parameters.groundSnapDistance), radius);

            DrawSlopeLimit(parameters, bottom - Vector3.up * radius);
        }

        private static void DrawSlopeLimit(MovementParams parameters, Vector3 foot)
        {
            const float length = 1.5f;
            float angle = parameters.maxSlopeAngle * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * length;

            Gizmos.color = SlopeColor;
            Gizmos.DrawLine(foot, foot + direction);
            Gizmos.DrawLine(foot, foot + new Vector3(-direction.x, direction.y, 0f));
        }

        private static void DrawWireCapsule(Vector3 bottom, Vector3 top, float radius)
        {
            Gizmos.DrawWireSphere(bottom, radius);
            Gizmos.DrawWireSphere(top, radius);

            Vector3[] offsets = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            foreach (Vector3 offset in offsets)
            {
                Gizmos.DrawLine(bottom + offset * radius, top + offset * radius);
            }
        }
    }
}
