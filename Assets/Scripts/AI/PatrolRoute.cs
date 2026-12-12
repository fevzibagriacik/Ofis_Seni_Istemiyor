using UnityEngine;

namespace OfisChibi.AI
{
    // A loop of points an NPC walks around. The points are child objects; move them in the Scene view.
    public class PatrolRoute : MonoBehaviour
    {
        [SerializeField] Transform[] points;

        int current;

        public Vector2 Current => points[current].position;
        public void Advance() => current = (current + 1) % points.Length;

        void OnDrawGizmos()
        {
            if (points == null || points.Length < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < points.Length; i++)
                Gizmos.DrawLine(points[i].position, points[(i + 1) % points.Length].position);
        }
    }
}
