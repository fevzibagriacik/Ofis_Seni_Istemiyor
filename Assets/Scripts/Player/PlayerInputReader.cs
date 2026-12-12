using UnityEngine;
using UnityEngine.InputSystem;

namespace OfisChibi.Player
{
    // The only script that talks to the Input System. Other scripts ask it for "where does the player want to go".
    // The actions come from Assets/Settings/InputSystem_Actions (keyboard WASD/arrows and gamepad stick).
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionReference moveAction;

        public Vector2 Move => moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;

        void OnEnable() => moveAction?.action.Enable();
        void OnDisable() => moveAction?.action.Disable();
    }
}
