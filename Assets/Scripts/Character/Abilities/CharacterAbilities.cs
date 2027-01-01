using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // The abilities of a character. The active personality decides which ones are available,
    // while what was spent or used stays with the character.
    // The motor asks this component at each step; the component never moves the character itself.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Character Abilities")]
    public class CharacterAbilities : MonoBehaviour
    {
        private readonly DoubleJumpController doubleJump = new DoubleJumpController();
        private readonly WallJumpController wallJump = new WallJumpController();
        private readonly DashController dash = new DashController();
        private readonly StabilizeController stabilize = new StabilizeController();

        // Double jump given by the active personality, or null.
        public DoubleJumpAbility DoubleJumpAbility { get; private set; }

        // Wall jump given by the active personality, or null.
        public WallJumpAbility WallJumpAbility { get; private set; }

        // Dash given by the active personality, or null.
        public DashAbility DashAbility { get; private set; }

        // Stabilize given by the active personality, or null.
        public StabilizeAbility StabilizeAbility { get; private set; }

        // Raised when Stabilize is used, with the ability that was used.
        public event Action<StabilizeAbility> StabilizeUsed;

        public DashController Dash => dash;
        public StabilizeController Stabilize => stabilize;
        public DoubleJumpController DoubleJump => doubleJump;
        public WallJumpController WallJump => wallJump;

        // True while the horizontal control is ignored after a wall jump.
        public bool IsControlLocked => wallJump.IsControlLocked;

        // True while a dash is going on.
        public bool IsDashing => dash.IsActive;

        // True when the double jump can be used now.
        public bool CanDoubleJump => DoubleJumpAbility != null && !doubleJump.IsSpent;

        // Replaces the available abilities, for example when the personality changes.
        public void SetAbilities(IReadOnlyList<AbilityDefinition> abilities)
        {
            DoubleJumpAbility = null;
            WallJumpAbility = null;
            DashAbility = null;
            StabilizeAbility = null;

            // A dash does not survive a change of personality, but its speed does.
            dash.End();

            if (abilities == null)
            {
                return;
            }

            foreach (AbilityDefinition ability in abilities)
            {
                if (ability is DoubleJumpAbility doubleJumpAbility && DoubleJumpAbility == null)
                {
                    DoubleJumpAbility = doubleJumpAbility;
                }
                else if (ability is WallJumpAbility wallJumpAbility && WallJumpAbility == null)
                {
                    WallJumpAbility = wallJumpAbility;
                }
                else if (ability is DashAbility dashAbility && DashAbility == null)
                {
                    DashAbility = dashAbility;
                }
                else if (ability is StabilizeAbility stabilizeAbility && StabilizeAbility == null)
                {
                    StabilizeAbility = stabilizeAbility;
                }
            }
        }

        // Updates the timers of both abilities at the start of a physics step.
        public void BeginStep(bool grounded, int wallSide, float deltaTime)
        {
            doubleJump.Update(grounded);
            wallJump.Update(grounded, wallSide, deltaTime);
        }

        // Updates the active ability at the start of a physics step and uses it when the button was pressed.
        public void UpdateActiveAbility(bool grounded, float moveInput, bool abilityPressed, float deltaTime)
        {
            dash.ObserveInput(moveInput);
            dash.Tick(deltaTime);
            stabilize.Tick(deltaTime);

            if (!abilityPressed)
            {
                return;
            }

            dash.TryStart(DashAbility, grounded, moveInput);

            if (stabilize.TryStart(StabilizeAbility))
            {
                StabilizeUsed?.Invoke(StabilizeAbility);
            }
        }

        // Restores the abilities as soon as the character is on the ground. The motor calls it
        // in the same step as the landing, so a jump made right away already finds them restored.
        public void RestoreOnGround(bool grounded)
        {
            if (!grounded)
            {
                return;
            }

            doubleJump.Update(true);
            wallJump.RestoreOnGround();
            dash.RestoreOnGround();
        }

        public float GetSlideLimit(float moveInput, float verticalSpeed)
        {
            return wallJump.GetSlideLimit(WallJumpAbility, moveInput, verticalSpeed);
        }

        public bool TryWallJump(MovementParams movement, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            bool jumped = WallJumpAbility != null && wallJump.TryJump(WallJumpAbility, movement, out velocity);

            // The push of the wall jump takes over from the dash and from the loss of its speed.
            if (jumped)
            {
                dash.Cancel();
            }

            return jumped;
        }

        public bool TryDoubleJump(MovementParams movement, out float speed)
        {
            speed = 0f;
            return doubleJump.TryUse(DoubleJumpAbility, movement, out speed);
        }
    }
}
