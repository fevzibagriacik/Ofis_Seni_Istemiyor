using System;
using OfisChibi.Player;
using UnityEngine;

namespace OfisChibi.AI
{
    // The NPC's eyes and ears.
    // Sight = in range AND inside the view cone (or very close) AND no wall/cover on the Raycast2D line.
    // Glass is not in the blocking layers, so NPCs see through it.
    public class NpcPerception : MonoBehaviour
    {
        [SerializeField] NpcConfig config;
        [SerializeField] NpcMotor motor;
        [Tooltip("Layers that block the line of sight (Walls, Cover).")]
        [SerializeField] LayerMask sightBlockers;
        [Tooltip("Height of the eyes above the feet, so the ray starts at the head.")]
        [SerializeField] float eyeHeight = 0.3f;

        PlayerStealth target;

        public event Action<Vector2> NoiseHeard;
        public Transform Target => target != null ? target.transform : null;

        // Found once, not every frame.
        void Start() => target = FindAnyObjectByType<PlayerStealth>();

        void OnEnable() => NoiseBus.NoiseMade += OnNoise;
        void OnDisable() => NoiseBus.NoiseMade -= OnNoise;

        public bool CanSeeTarget()
        {
            if (target == null) return false;
            if (config.fooledByBusyFake && target.IsBusyFaking) return false;

            Vector2 eye = motor.Position + Vector2.up * eyeHeight;
            Vector2 toTarget = (Vector2)target.transform.position + Vector2.up * eyeHeight - eye;
            float distance = toTarget.magnitude;

            if (distance > config.viewDistance) return false;
            bool inCone = Vector2.Angle(motor.Heading, toTarget) <= config.viewAngle * 0.5f;
            if (!inCone && distance > config.nearSenseDistance) return false;

            // Line of sight: anything on the blocking layers between the eyes and the player hides them.
            return Physics2D.Raycast(eye, toTarget / distance, distance, sightBlockers).collider == null;
        }

        void OnNoise(Vector2 position, float radius)
        {
            if (Vector2.Distance(position, motor.Position) <= radius * config.hearingMultiplier)
                NoiseHeard?.Invoke(position);
        }

        // Draws the view cone in the Scene view when the NPC is selected.
        void OnDrawGizmosSelected()
        {
            if (config == null || motor == null) return;
            Vector2 p = transform.position;
            Vector2 heading = Application.isPlaying ? motor.Heading : Vector2.down;
            Gizmos.color = Color.yellow;
            Vector2 left = Quaternion.Euler(0, 0, config.viewAngle * 0.5f) * heading;
            Vector2 right = Quaternion.Euler(0, 0, -config.viewAngle * 0.5f) * heading;
            Gizmos.DrawLine(p, p + left * config.viewDistance);
            Gizmos.DrawLine(p, p + right * config.viewDistance);
            Gizmos.DrawWireSphere(p, config.nearSenseDistance);
        }
    }
}
