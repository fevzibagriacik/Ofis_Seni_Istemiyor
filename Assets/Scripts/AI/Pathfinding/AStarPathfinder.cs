using System.Collections.Generic;
using UnityEngine;

namespace OfisChibi.AI.Pathfinding
{
    // A* on a grid of walkable / blocked cells. Moves in 8 directions, but never cuts a corner
    // past a blocked cell (so NPCs do not clip desks or wall corners).
    public class AStarPathfinder
    {
        const float Straight = 1f;
        const float Diagonal = 1.4142f;

        static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        readonly bool[,] walkable;
        readonly int width, height;

        public AStarPathfinder(bool[,] walkable)
        {
            this.walkable = walkable;
            width = walkable.GetLength(0);
            height = walkable.GetLength(1);
        }

        public bool IsWalkable(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height && walkable[c.x, c.y];

        // Returns the cells from start to goal (both included), or null if the goal cannot be reached.
        public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
        {
            if (!IsWalkable(goal)) return null;

            var open = new List<Vector2Int> { start };          // cells to look at
            var closed = new HashSet<Vector2Int>();             // cells already finished
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var g = new Dictionary<Vector2Int, float> { [start] = 0f };             // cost from start
            var f = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) }; // g + estimate to goal

            while (open.Count > 0)
            {
                var current = Lowest(open, f);
                if (current == goal) return Rebuild(cameFrom, current);

                open.Remove(current);
                closed.Add(current);

                foreach (var dir in Directions)
                {
                    var next = current + dir;
                    if (!IsWalkable(next) || closed.Contains(next)) continue;

                    bool diagonal = dir.x != 0 && dir.y != 0;
                    if (diagonal && (!IsWalkable(new Vector2Int(current.x + dir.x, current.y)) ||
                                     !IsWalkable(new Vector2Int(current.x, current.y + dir.y))))
                        continue; // no corner cutting

                    float cost = g[current] + (diagonal ? Diagonal : Straight);
                    if (g.TryGetValue(next, out float old) && cost >= old) continue;

                    cameFrom[next] = current;
                    g[next] = cost;
                    f[next] = cost + Heuristic(next, goal);
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return null;
        }

        // Octile distance: the exact cost on an empty 8-direction grid, so A* stays optimal.
        static float Heuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
            return Straight * (dx + dy) + (Diagonal - 2f * Straight) * Mathf.Min(dx, dy);
        }

        // The level is small (30x20), so a simple scan is fast enough instead of a priority queue.
        static Vector2Int Lowest(List<Vector2Int> open, Dictionary<Vector2Int, float> f)
        {
            var best = open[0];
            foreach (var c in open) if (f[c] < f[best]) best = c;
            return best;
        }

        static List<Vector2Int> Rebuild(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
        {
            var path = new List<Vector2Int> { end };
            while (cameFrom.TryGetValue(end, out var prev)) { end = prev; path.Add(end); }
            path.Reverse();
            return path;
        }
    }
}
