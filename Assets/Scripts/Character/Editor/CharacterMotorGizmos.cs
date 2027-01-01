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
        private static Color DoubleJumpColor => new Color(0.4f, 1f, 0.4f);
        private static Color WallJumpColor => new Color(1f, 0.6f, 0.9f);
        private static Color DashColor => new Color(1f, 0.5f, 0.1f);
        private static Color StabilizeColor => new Color(0.4f, 0.8f, 1f);

        private const int CircleSegments = 48;

        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawGizmos(CharacterMotor motor, GizmoType gizmoType)
        {
            motor.TryGetComponent(out PersonalityBody personalityBody);
            PersonalityDefinition personality = personalityBody != null ? personalityBody.Preview : null;
            MovementParams parameters = personality != null && personality.movementParams != null ? personality.movementParams : motor.Parameters;
            if (parameters == null || !motor.TryGetComponent(out CapsuleCollider capsule))
            {
                return;
            }

            Vector3 position = motor.transform.position;
            DrawJumpArc(parameters, position, true, FullJumpColor);
            DrawJumpArc(parameters, position, false, ShortJumpColor);
            DrawAbilityArcs(parameters, personality, position);
            DrawCollisionChecks(parameters, capsule, position, motor.IsGrounded);
        }

        // Draws the arcs of the abilities of the personality: the double jump from the top of a full jump,
        // and the wall jump away from a wall on either side.
        private static void DrawAbilityArcs(MovementParams parameters, PersonalityDefinition personality, Vector3 origin)
        {
            if (personality == null || personality.abilities == null)
            {
                return;
            }

            var path = new List<Vector2>();
            foreach (AbilityDefinition ability in personality.abilities)
            {
                if (ability is DoubleJumpAbility doubleJump)
                {
                    AbilityTrajectory.SimulateDoubleJump(parameters, doubleJump, Time.fixedDeltaTime, path);
                    DrawPath(path, origin, DoubleJumpColor, false);
                }
                else if (ability is DashAbility dash)
                {
                    DrawDashDistance(dash, origin);
                }
                else if (ability is StabilizeAbility stabilize)
                {
                    DrawCircle(origin, stabilize.radius, StabilizeColor);
                }
                else if (ability is WallJumpAbility wallJump)
                {
                    AbilityTrajectory.SimulateWallJump(parameters, wallJump, Time.fixedDeltaTime, path);
                    DrawPath(path, origin, WallJumpColor, true);
                }
            }
        }

        // Draws the reach of Stabilize as a circle around the character.
        private static void DrawCircle(Vector3 center, float radius, Color color)
        {
            Gizmos.color = color;
            Vector3 previous = center + new Vector3(radius, 0f, 0f);

            for (int i = 1; i <= CircleSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / CircleSegments;
                Vector3 next = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }

        // Draws how far one dash goes on each side, with a mark at the end.
        private static void DrawDashDistance(DashAbility dash, Vector3 origin)
        {
            Gizmos.color = DashColor;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = origin + new Vector3(side * dash.Distance, 0f, 0f);
                Gizmos.DrawLine(origin, end);
                Gizmos.DrawLine(end + Vector3.down * 0.3f, end + Vector3.up * 0.3f);
            }
        }

        private static void DrawPath(List<Vector2> path, Vector3 origin, Color color, bool mirror)
        {
            for (int side = 1; side >= (mirror ? -1 : 1); side -= 2)
            {
                Gizmos.color = side > 0 ? color : new Color(color.r, color.g, color.b, 0.35f);
                for (int i = 1; i < path.Count; i++)
                {
                    Gizmos.DrawLine(ToWorld(origin, path[i - 1], side), ToWorld(origin, path[i], side));
                }
            }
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
