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

        // Double jump given by the active personality, or null.
        public DoubleJumpAbility DoubleJumpAbility { get; private set; }

        // Wall jump given by the active personality, or null.
        public WallJumpAbility WallJumpAbility { get; private set; }

        public DoubleJumpController DoubleJump => doubleJump;
        public WallJumpController WallJump => wallJump;

        // True while the horizontal control is ignored after a wall jump.
        public bool IsControlLocked => wallJump.IsControlLocked;

        // True when the double jump can be used now.
        public bool CanDoubleJump => DoubleJumpAbility != null && !doubleJump.IsSpent;

        // Replaces the available abilities, for example when the personality changes.
        public void SetAbilities(IReadOnlyList<AbilityDefinition> abilities)
        {
            DoubleJumpAbility = null;
            WallJumpAbility = null;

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
            }
        }

        // Updates the timers of both abilities at the start of a physics step.
        public void BeginStep(bool grounded, int wallSide, float deltaTime)
        {
            doubleJump.Update(grounded);
            wallJump.Update(grounded, wallSide, deltaTime);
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
        }

        public float GetSlideLimit(float moveInput, float verticalSpeed)
        {
            return wallJump.GetSlideLimit(WallJumpAbility, moveInput, verticalSpeed);
        }

        public bool TryWallJump(MovementParams movement, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            return WallJumpAbility != null && wallJump.TryJump(WallJumpAbility, movement, out velocity);
        }

        public bool TryDoubleJump(MovementParams movement, out float speed)
        {
            speed = 0f;
            return doubleJump.TryUse(DoubleJumpAbility, movement, out speed);
        }
    }
}
