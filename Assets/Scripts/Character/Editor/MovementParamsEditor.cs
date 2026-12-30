using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectSplit.Character.Editor
{
    // Inspector for MovementParams: grouped sections, warnings for odd values and the derived values.
    [CustomEditor(typeof(MovementParams))]
    public class MovementParamsEditor : UnityEditor.Editor
    {
        private VisualElement warningList;
        private VisualElement derivedList;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();

            AddSection(root, "Run",
                nameof(MovementParams.maxRunSpeed),
                nameof(MovementParams.groundAcceleration),
                nameof(MovementParams.groundDeceleration),
                nameof(MovementParams.airAcceleration),
                nameof(MovementParams.airDeceleration));

            AddSection(root, "Jump",
                nameof(MovementParams.jumpHeight),
                nameof(MovementParams.minJumpHeight),
                nameof(MovementParams.timeToJumpApex),
                nameof(MovementParams.coyoteTime),
                nameof(MovementParams.jumpBufferTime));

            AddSection(root, "Fall",
                nameof(MovementParams.fallGravityMultiplier),
                nameof(MovementParams.maxFallSpeed));

            AddSection(root, "Collision",
                nameof(MovementParams.maxSlopeAngle),
                nameof(MovementParams.skinWidth),
                nameof(MovementParams.groundCheckDistance),
                nameof(MovementParams.groundSnapDistance));

            warningList = new VisualElement();
            root.Add(warningList);

            var derivedFoldout = new Foldout { text = "Derived values (read only)", value = true };
            derivedList = new VisualElement();
            derivedFoldout.Add(derivedList);
            root.Add(derivedFoldout);

            Refresh();
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            return root;
        }

        private void AddSection(VisualElement root, string title, params string[] fieldNames)
        {
            var foldout = new Foldout { text = title, value = true };
            foreach (string fieldName in fieldNames)
            {
                foldout.Add(new PropertyField(serializedObject.FindProperty(fieldName)));
            }

            root.Add(foldout);
        }

        private void Refresh()
        {
            var parameters = (MovementParams)target;
            RefreshWarnings(parameters);
            RefreshDerivedValues(parameters);
        }

        private void RefreshWarnings(MovementParams parameters)
        {
            warningList.Clear();

            if (parameters.coyoteTime <= 0f)
            {
                AddWarning("Coyote time is 0, so the character cannot jump even while standing on the ground.");
            }

            if (parameters.jumpBufferTime <= 0f)
            {
                AddWarning("Jump buffer time is 0, so a jump press is never accepted.");
            }

            if (parameters.minJumpHeight >= parameters.jumpHeight)
            {
                AddWarning("Minimum jump height is not lower than the full jump height, so the jump height cannot vary.");
            }

            if (parameters.maxRunSpeed <= 0f || parameters.groundAcceleration <= 0f)
            {
                AddWarning("Top speed or ground acceleration is 0, so the character cannot run.");
            }

            if (parameters.groundDeceleration <= 0f)
            {
                AddWarning("Ground deceleration is 0, so the character never stops on the ground.");
            }

            if (parameters.groundSnapDistance < parameters.groundCheckDistance)
            {
                AddWarning("Ground snap distance is smaller than the ground check distance, so the character may lift off slopes.");
            }

            if (parameters.maxFallSpeed < parameters.JumpVelocity)
            {
                AddWarning("Maximum fall speed is lower than the jump launch speed, so falling is capped slower than rising.");
            }

            if (parameters.maxSlopeAngle > 60f)
            {
                AddWarning("Maximum slope angle is above 60 degrees, so almost any surface counts as ground.");
            }
        }

        private void RefreshDerivedValues(MovementParams parameters)
        {
            derivedList.Clear();

            JumpPrediction fullJump = parameters.FullJump;
            JumpPrediction shortJump = parameters.ShortJump;

            AddDerived("Gravity", $"{parameters.Gravity:0.##} units/s²");
            AddDerived("Jump launch speed", $"{parameters.JumpVelocity:0.##} units/s");
            AddDerived("Time to reach the apex", $"{fullJump.TimeToApex:0.###} s");
            AddDerived("Fall time from the apex", $"{fullJump.FallTime:0.###} s");
            AddDerived("Air time of a full jump", $"{fullJump.Duration:0.###} s");
            AddDerived("Full jump height", $"{fullJump.Height:0.###} units");
            AddDerived("Shortest jump height", $"{shortJump.Height:0.###} units");
            AddDerived("Maximum jump distance", $"{fullJump.Distance:0.##} units");

            if (parameters.groundAcceleration > 0f)
            {
                AddDerived("Time to reach top speed", $"{parameters.maxRunSpeed / parameters.groundAcceleration:0.###} s");
            }
        }

        private void AddWarning(string message)
        {
            warningList.Add(new HelpBox(message, HelpBoxMessageType.Warning));
        }

        private void AddDerived(string label, string value)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;

            var name = new Label(label);
            name.style.minWidth = 180f;
            name.style.flexGrow = 1f;

            row.Add(name);
            row.Add(new Label(value));
            derivedList.Add(row);
        }
    }
}
