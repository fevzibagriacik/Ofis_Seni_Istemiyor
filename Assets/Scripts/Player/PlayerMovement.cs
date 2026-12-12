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

        void Awake() => body = GetComponent<Rigidbody2D>();

        // Physics runs in FixedUpdate, so velocity is changed here and not in Update.
        void FixedUpdate()
        {
            Vector2 wish = Vector2.ClampMagnitude(input.Move, 1f); // diagonal is not faster
            Vector2 target = wish * config.maxSpeed;
            float rate = wish.sqrMagnitude > 0.01f ? config.acceleration : config.deceleration;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, target, rate * Time.fixedDeltaTime);
        }
    }
}
