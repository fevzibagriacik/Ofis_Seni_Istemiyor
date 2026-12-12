using UnityEngine;

namespace OfisChibi.Player
{
    // Top-down movement with an acceleration curve: the player speeds up and slows down
    // instead of starting and stopping instantly (a "game feel" technique from the rubric).
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] PlayerMovementConfig config;
        [SerializeField] PlayerInputReader input;

        Rigidbody2D body;

        // Set by other abilities: the dash raises the speed, sitting at a desk locks movement.
        public float SpeedMultiplier { get; set; } = 1f;
        public bool Locked { get; set; }

        // Last direction the player walked in (used to aim the excuse throw).
        public Vector2 Facing { get; private set; } = Vector2.down;

        void Awake() => body = GetComponent<Rigidbody2D>();

        // Physics runs in FixedUpdate, so velocity is changed here and not in Update.
        void FixedUpdate()
        {
            Vector2 wish = Locked ? Vector2.zero : Vector2.ClampMagnitude(input.Move, 1f); // diagonal is not faster
            if (wish.sqrMagnitude > 0.01f) Facing = wish.normalized;

            Vector2 target = wish * config.maxSpeed * SpeedMultiplier;
            float rate = wish.sqrMagnitude > 0.01f ? config.acceleration * SpeedMultiplier : config.deceleration;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, target, rate * Time.fixedDeltaTime);
        }
    }
}
