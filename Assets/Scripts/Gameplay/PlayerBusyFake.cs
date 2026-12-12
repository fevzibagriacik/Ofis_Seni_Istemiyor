using OfisChibi.Characters;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.Gameplay
{
    // While faking work the player stands still at the desk, facing it, and IsBusyFaking is on
    // (the Micromanager walks past; HR is not fooled). Any movement key ends it.
    public class PlayerBusyFake : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerMovement movement;
        [SerializeField] PlayerStealth stealth;
        [SerializeField] CharacterFacing facing;

        BusyDesk desk;
        float ignoreMoveUntil;

        public bool Active => desk != null;

        public void Begin(BusyDesk target)
        {
            if (Active) return;
            desk = target;
            desk.SetBusy(true);
            stealth.IsBusyFaking = true;
            movement.Locked = true;

            var body = GetComponent<Rigidbody2D>();
            body.position = desk.Seat;
            body.linearVelocity = Vector2.zero;
            facing.LookAt(Vector2.up);              // back to the camera, eyes on the screen
            ignoreMoveUntil = Time.time + 0.2f;     // a key held while sitting down does not end it at once
        }

        public void End()
        {
            if (!Active) return;
            desk.SetBusy(false);
            desk = null;
            stealth.IsBusyFaking = false;
            movement.Locked = false;
        }

        void Update()
        {
            if (Active && Time.time > ignoreMoveUntil && input.Move.sqrMagnitude > 0.1f) End();
        }
    }
}
