using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace OfisChibi.AI.Pathfinding
{
    // Turns the level's Tilemaps into a walkable grid for A*.
    // A cell is walkable when it has floor, no wall/glass tile, and no solid prop standing on it.
    public class NavGrid : MonoBehaviour
    {
        [SerializeField] Tilemap floor;
        [SerializeField] Tilemap[] blockingTilemaps;
        [Tooltip("Layers of props that block walking (desks, cabinets, plants...).")]
        [SerializeField] LayerMask obstacleLayers;
        [Tooltip("Size of the box used to test a cell for props, in tiles.")]
        [SerializeField] float obstacleProbe = 0.7f;

        AStarPathfinder finder;
        BoundsInt bounds;

        // Built in Start, when every prop collider in the scene exists.
        void Start() => Build();

        public void Build()
        {
            floor.CompressBounds();
            bounds = floor.cellBounds;
            var walkable = new bool[bounds.size.x, bounds.size.y];

            for (int x = 0; x < bounds.size.x; x++)
            for (int y = 0; y < bounds.size.y; y++)
                walkable[x, y] = IsOpenCell(new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0));

            finder = new AStarPathfinder(walkable);
        }

        bool IsOpenCell(Vector3Int cell)
        {
            if (!floor.HasTile(cell)) return false;
            foreach (var map in blockingTilemaps) if (map.HasTile(cell)) return false;
            var center = floor.GetCellCenterWorld(cell);
            return Physics2D.OverlapBox(center, Vector2.one * obstacleProbe, 0f, obstacleLayers) == null;
        }

        public Vector2Int WorldToCell(Vector2 world) => (Vector2Int)(floor.WorldToCell(world) - bounds.min);
        public Vector2 CellToWorld(Vector2Int cell) => floor.GetCellCenterWorld((Vector3Int)cell + bounds.min);
        public bool IsWalkable(Vector2Int cell) => finder != null && finder.IsWalkable(cell);

        // World-space waypoints from one point to another, or null when there is no way.
        public List<Vector2> FindPath(Vector2 from, Vector2 to)
        {
            if (finder == null) Build();
            var cells = finder.FindPath(WorldToCell(from), NearestWalkable(WorldToCell(to)));
            if (cells == null) return null;
            var points = new List<Vector2>(cells.Count);
            foreach (var c in cells) points.Add(CellToWorld(c));
            return points;
        }

        // A noise or a player can be on a blocked cell (next to a desk); walk to the closest free cell instead.
        public Vector2Int NearestWalkable(Vector2Int cell)
        {
            if (IsWalkable(cell)) return cell;
            for (int r = 1; r <= 3; r++)
            for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                var c = new Vector2Int(cell.x + dx, cell.y + dy);
                if (IsWalkable(c)) return c;
            }
            return cell;
        }
    }
}
