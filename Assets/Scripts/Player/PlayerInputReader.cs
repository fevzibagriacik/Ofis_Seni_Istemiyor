using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OfisChibi.Player
{
    // The only script that talks to the Input System. Other scripts ask it for "where does the player want to go"
    // or listen to its button events. Actions come from Assets/Settings/InputSystem_Actions:
    // Move = WASD/arrows/stick, Interact = E, Attack = left mouse/Q/Enter (throw excuse), Sprint = Left Shift (dash).
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionReference moveAction;
        [SerializeField] InputActionReference interactAction;
        [SerializeField] InputActionReference throwAction;
        [SerializeField] InputActionReference dashAction;

        // Private copies of the actions: this player owns them, so no state is shared with other
        // scenes or objects using the same asset. They are created with the player and disposed with it.
        InputAction move, interact, throwNote, dash;

        public event Action InteractPressed;
        public event Action ThrowPressed;
        public event Action DashPressed;

        public Vector2 Move => move != null ? move.ReadValue<Vector2>() : Vector2.zero;

        void Awake()
        {
            move = Copy(moveAction);
            interact = Copy(interactAction);
            throwNote = Copy(throwAction);
            dash = Copy(dashAction);
        }

        void OnEnable()
        {
            move?.Enable();
            Listen(interact, OnInteract);
            Listen(throwNote, OnThrow);
            Listen(dash, OnDash);
        }

        void OnDisable()
        {
            move?.Disable();
            Stop(interact, OnInteract);
            Stop(throwNote, OnThrow);
            Stop(dash, OnDash);
        }

        void OnDestroy()
        {
            move?.Dispose();
            interact?.Dispose();
            throwNote?.Dispose();
            dash?.Dispose();
        }

        void OnInteract(InputAction.CallbackContext _) => InteractPressed?.Invoke();
        void OnThrow(InputAction.CallbackContext _) => ThrowPressed?.Invoke();
        void OnDash(InputAction.CallbackContext _) => DashPressed?.Invoke();

        static InputAction Copy(InputActionReference reference) => reference != null ? reference.action.Clone() : null;

        static void Listen(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action == null) return;
            action.performed += handler;
            action.Enable();
        }

        static void Stop(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action == null) return;
            action.performed -= handler;
            action.Disable();
        }
    }
}
