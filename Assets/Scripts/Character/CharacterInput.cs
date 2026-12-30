using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectSplit.Character
{
    // Reads keyboard and gamepad input and keeps it until the motor consumes it.
    public class CharacterInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actionsAsset;
        [SerializeField] private string actionMapName = "Gameplay";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string jumpActionName = "Jump";

        private InputActionAsset actions;
        private InputActionMap map;
        private InputAction moveAction;
        private InputAction jumpAction;
        private bool jumpPressedLatched;

        // Horizontal axis in the range -1 to 1.
        public float Move { get; private set; }

        // True while the jump button is held down.
        public bool JumpHeld { get; private set; }

        // Returns true once for each jump press, even if it happened between two physics steps.
        public bool ConsumeJumpPressed()
        {
            bool pressed = jumpPressedLatched;
            jumpPressedLatched = false;
            return pressed;
        }

        private void Awake()
        {
            // Each character owns a copy so that devices can be paired per player later.
            actions = Instantiate(actionsAsset);
            map = actions.FindActionMap(actionMapName, true);
            moveAction = map.FindAction(moveActionName, true);
            jumpAction = map.FindAction(jumpActionName, true);
        }

        private void OnEnable()
        {
            map.Enable();
        }

        private void OnDisable()
        {
            map.Disable();
            Move = 0f;
            JumpHeld = false;
            jumpPressedLatched = false;
        }

        private void OnDestroy()
        {
            if (actions != null)
            {
                Destroy(actions);
            }
        }

        private void Update()
        {
            Move = Mathf.Clamp(moveAction.ReadValue<Vector2>().x, -1f, 1f);
            JumpHeld = jumpAction.IsPressed();

            if (jumpAction.WasPressedThisFrame())
            {
                jumpPressedLatched = true;
            }
        }
    }
}
