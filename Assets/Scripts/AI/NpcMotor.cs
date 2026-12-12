using System.Collections.Generic;
using OfisChibi.AI.Pathfinding;
using OfisChibi.Characters;
using UnityEngine;

namespace OfisChibi.AI
{
    // Walks the NPC along an A* path, cell center by cell center, using Rigidbody2D velocity.
    // The brain decides where to go; the motor only knows how to get there.
    [RequireComponent(typeof(Rigidbody2D))]
    public class NpcMotor : MonoBehaviour
    {
        [SerializeField] NavGrid grid;
        [SerializeField] CharacterFacing facing;
        [Tooltip("Distance at which a waypoint counts as reached.")]
        [SerializeField] float waypointTolerance = 0.1f;

        Rigidbody2D body;
        List<Vector2> path;
        int index;

        public float Speed { get; set; } = 1.5f;
        public Vector2 Heading { get; private set; } = Vector2.down; // where the NPC looks
        public bool Arrived => path == null || index >= path.Count;
        public Vector2 Position => body.position;

        void Awake() => body = GetComponent<Rigidbody2D>();

        public bool MoveTo(Vector2 destination)
        {
            path = grid.FindPath(body.position, destination);
            index = 1; // path[0] is the cell the NPC already stands in
            return path != null;
        }

        public void Stop()
        {
            path = null;
            body.linearVelocity = Vector2.zero;
        }

        // Turn without moving (looking around, looking at a noise).
        public void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Heading = direction.normalized;
            facing.LookAt(Heading);
        }

        void FixedUpdate()
        {
            if (Arrived)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toWaypoint = path[index] - body.position;
            if (toWaypoint.magnitude < waypointTolerance)
            {
                index++;
                return;
            }

            Heading = toWaypoint.normalized;
            body.linearVelocity = Heading * Speed;
        }
    }
}
