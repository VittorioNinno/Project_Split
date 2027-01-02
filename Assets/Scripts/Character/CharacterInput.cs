using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;

namespace ProjectSplit.Character
{
    // Reads keyboard and gamepad input and keeps it until the motor consumes it.
    // By default it listens to every device. Assign devices to give each character its own.
    // The copy of the actions is created when the component is enabled and destroyed when it is disabled.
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

        [Tooltip("Name of the ability button action. Each personality uses its own ability with it.")]
        [FormerlySerializedAs("abilityActionName")]
        [SerializeField] private string abilityActionName = "Ability";

        [Tooltip("Name of the button that selects the previous personality.")]
        [SerializeField] private string previousPersonalityActionName = "PreviousPersonality";

        [Tooltip("Name of the button that selects the next personality.")]
        [SerializeField] private string nextPersonalityActionName = "NextPersonality";

        private InputActionAsset actions;
        private InputActionMap map;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction abilityAction;
        private InputAction previousPersonalityAction;
        private InputAction nextPersonalityAction;
        private bool jumpPressedLatched;
        private bool abilityPressedLatched;

        // Null means every device. An empty array means no device at all.
        private InputDevice[] assignedDevices;

        // Raised with -1 or +1 when the player asks for the previous or the next personality.
        public event Action<int> PersonalityStepRequested;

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

        // True in the frame the named action was used. False for an unknown action or while the input is off.
        public bool WasPerformedThisFrame(string actionName)
        {
            InputAction action = map?.FindAction(actionName);
            return action != null && action.WasPerformedThisFrame();
        }

        // The key or button of the named action for the device the player used last. Empty for an unknown action.
        public string GetBindingLabel(string actionName)
        {
            InputAction action = map?.FindAction(actionName);
            if (action == null)
            {
                return string.Empty;
            }

            string group = UsesGamepad() ? "Gamepad" : "Keyboard";

            for (int index = 0; index < action.bindings.Count; index++)
            {
                InputBinding binding = action.bindings[index];
                bool inGroup = !binding.isPartOfComposite && binding.groups != null && binding.groups.Contains(group);
                bool compositeInGroup = binding.isComposite && HasPartInGroup(action, index, group);

                if (inGroup || compositeInGroup)
                {
                    return action.GetBindingDisplayString(index, InputBinding.DisplayStringOptions.DontIncludeInteractions);
                }
            }

            return string.Empty;
        }

        private static bool HasPartInGroup(InputAction action, int compositeIndex, string group)
        {
            for (int index = compositeIndex + 1; index < action.bindings.Count && action.bindings[index].isPartOfComposite; index++)
            {
                string groups = action.bindings[index].groups;
                if (groups != null && groups.Contains(group))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool UsesGamepad()
        {
            Gamepad gamepad = Gamepad.current;
            Keyboard keyboard = Keyboard.current;
            return gamepad != null && (keyboard == null || gamepad.lastUpdateTime > keyboard.lastUpdateTime);
        }

        // Returns true once for each ability press, even if it happened between two physics steps.
        public bool ConsumeAbilityPressed()
        {
            bool pressed = abilityPressedLatched;
            abilityPressedLatched = false;
            return pressed;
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
            }
        }

        private void OnEnable()
        {
            CreateActions();
            InputSystem.onDeviceChange += OnDeviceChange;
            map.Enable();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            DestroyActions();
            ClearInput();
        }

        private void Update()
        {
            Move = Mathf.Clamp(moveAction.ReadValue<Vector2>().x, -1f, 1f);
            JumpHeld = jumpAction.IsPressed();

            if (jumpAction.WasPressedThisFrame())
            {
                jumpPressedLatched = true;
            }

            if (abilityAction.WasPressedThisFrame())
            {
                abilityPressedLatched = true;
            }

            if (previousPersonalityAction.WasPressedThisFrame())
            {
                PersonalityStepRequested?.Invoke(-1);
            }

            if (nextPersonalityAction.WasPressedThisFrame())
            {
                PersonalityStepRequested?.Invoke(1);
            }
        }

        // Makes a private copy of the actions, so that each character can have its own devices.
        private void CreateActions()
        {
            actions = InputActionAsset.FromJson(actionsAsset.ToJson());
            map = actions.FindActionMap(actionMapName, true);
            moveAction = map.FindAction(moveActionName, true);
            jumpAction = map.FindAction(jumpActionName, true);
            abilityAction = map.FindAction(abilityActionName, true);
            previousPersonalityAction = map.FindAction(previousPersonalityActionName, true);
            nextPersonalityAction = map.FindAction(nextPersonalityActionName, true);
            ApplyDevices();
        }

        private void DestroyActions()
        {
            if (actions == null)
            {
                return;
            }

            actions.Disable();
            Destroy(actions);
            actions = null;
            map = null;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            bool relevant = change == InputDeviceChange.Added
                || change == InputDeviceChange.Removed
                || change == InputDeviceChange.Disconnected
                || change == InputDeviceChange.Reconnected;

            if (relevant && assignedDevices != null && Array.IndexOf(assignedDevices, device) >= 0)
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
            abilityPressedLatched = false;
        }
    }
}
