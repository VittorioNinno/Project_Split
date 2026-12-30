using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectSplit.Character
{
    // Reads keyboard and gamepad input and keeps it until the motor consumes it.
    // By default it listens to every device. Assign devices to give each character its own.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Character Input")]
    public class CharacterInput : MonoBehaviour
    {
        [Header("Actions")]
        [Tooltip("Input actions asset. Each character uses its own copy of it.")]
        [SerializeField] private InputActionAsset actionsAsset;

        [Tooltip("Name of the action map that holds the gameplay actions.")]
        [SerializeField] private string actionMapName = "Gameplay";

        [Tooltip("Name of the action that gives the horizontal movement.")]
        [SerializeField] private string moveActionName = "Move";

        [Tooltip("Name of the jump button action.")]
        [SerializeField] private string jumpActionName = "Jump";

        private InputActionAsset actions;
        private InputActionMap map;
        private InputAction moveAction;
        private InputAction jumpAction;
        private bool jumpPressedLatched;

        // Null means every device. An empty array means no device at all.
        private InputDevice[] assignedDevices;

        // Horizontal axis in the range -1 to 1.
        public float Move { get; private set; }

        // True while the jump button is held down.
        public bool JumpHeld { get; private set; }

        // Restricts this character to the given devices. An empty list means it responds to nothing.
        public void AssignDevices(params InputDevice[] devices)
        {
            assignedDevices = devices != null ? (InputDevice[])devices.Clone() : new InputDevice[0];
            ApplyDevices();
        }

        // Makes this character listen to every device again.
        public void ClearDevices()
        {
            assignedDevices = null;
            ApplyDevices();
        }

        // Returns true once for each jump press, even if it happened between two physics steps.
        public bool ConsumeJumpPressed()
        {
            bool pressed = jumpPressedLatched;
            jumpPressedLatched = false;
            return pressed;
        }

        private void Awake()
        {
            if (actionsAsset == null)
            {
                Debug.LogError("CharacterInput needs an input actions asset. The component was disabled.", this);
                enabled = false;
                return;
            }

            // Each character owns a copy so that its devices can differ from the others.
            actions = Instantiate(actionsAsset);
            map = actions.FindActionMap(actionMapName, true);
            moveAction = map.FindAction(moveActionName, true);
            jumpAction = map.FindAction(jumpActionName, true);
            ApplyDevices();
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            map.Enable();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            map.Disable();
            ClearInput();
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

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            bool relevant = change == InputDeviceChange.Added
                || change == InputDeviceChange.Removed
                || change == InputDeviceChange.Disconnected
                || change == InputDeviceChange.Reconnected;

            if (relevant && assignedDevices != null && System.Array.IndexOf(assignedDevices, device) >= 0)
            {
                ApplyDevices();
            }
        }

        // Applies the device filter to the actions, using only the devices that are connected,
        // and clears any input that was held so nothing keeps running on its own.
        private void ApplyDevices()
        {
            ClearInput();

            if (actions == null)
            {
                return;
            }

            if (assignedDevices == null)
            {
                actions.devices = null;
                return;
            }

            var connected = new List<InputDevice>();
            foreach (InputDevice device in assignedDevices)
            {
                if (device != null && device.added)
                {
                    connected.Add(device);
                }
            }

            actions.devices = connected.ToArray();
        }

        private void ClearInput()
        {
            Move = 0f;
            JumpHeld = false;
            jumpPressedLatched = false;
        }
    }
}
