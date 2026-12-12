using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using OfisChibi.AI;
using OfisChibi.AI.Pathfinding;
using OfisChibi.CameraRig;

namespace OfisChibi.EditorTools
{
    // Level import tool: reads the ASCII floor plan from Antigravity (Assets/Level/demo_floor_grid.txt)
    // and paints it into real Tilemaps in DemoFloor.unity. After that the level is edited
    // by hand with the Tile Palette; running this again rebuilds the "Level" object from the text.
    public static class DemoFloorBuilder
    {
        public const string ScenePath = "Assets/Scenes/DemoFloor.unity";
        const string GridPath = "Assets/Level/demo_floor_grid.txt";
        const string TemplateScene = "Assets/Scenes/SampleScene.unity";

        // Floor letters and the tiles they use.
        static readonly Dictionary<char, string[]> FloorTiles = new Dictionary<char, string[]>
        {
            { '.', new[] { "floor_carpet_a", "floor_carpet_a", "floor_carpet_a", "floor_carpet_b", "floor_carpet_c" } },
            { 'k', new[] { "floor_kitchen_a", "floor_kitchen_b" } },
            { 'm', new[] { "floor_meeting_wood" } },
            { 'l', new[] { "floor_lobby_marble" } },
            { 'f', new[] { "floor_copyroom_tile" } },
        };

        // Prop letters -> prefab name and width in tiles.
        static readonly Dictionary<char, (string prefab, int width)> PropLetters = new Dictionary<char, (string, int)>
        {
            { 'B', ("Cabinet", 1) }, { 'T', ("Plant", 1) }, { 'S', ("Chair", 1) }, { 'U', ("Trash", 1) },
            { 'D', ("Desk", 2) }, { 'K', ("CoffeeMachine", 1) }, { 'W', ("Microwave", 1) }, { 'F', ("Copier", 1) },
            { 'Z', ("GoalForm", 1) }, { 'c', ("CoffeeCup", 1) }, { 'e', ("ExcuseNote", 1) }, { 'A', ("Elevator", 2) },
        };

        // Spawn letters -> marker name and the character prefab placed there.
        static readonly Dictionary<char, (string name, string prefab)> SpawnLetters = new Dictionary<char, (string, string)>
        {
            { 'P', ("Spawn_Player", "Player") },
            { 'M', ("Spawn_Micromanager", "Micromanager") },
            { 'H', ("Spawn_HR", "HR") },
        };

        // Patrol loops from teslim/001/map/map_grid.md, in grid coordinates (x right, y down from the top row).
        static readonly Dictionary<string, Vector2Int[]> PatrolLoops = new Dictionary<string, Vector2Int[]>
        {
            { "Micromanager", new[] { new Vector2Int(11, 9), new Vector2Int(11, 4), new Vector2Int(17, 4), new Vector2Int(17, 13), new Vector2Int(11, 13) } },
            { "HR", new[] { new Vector2Int(24, 10), new Vector2Int(26, 10), new Vector2Int(26, 15), new Vector2Int(21, 15), new Vector2Int(21, 10) } },
        };

        static string[] rows;
        static int Width => rows[0].Length;
        static int Height => rows.Length;

        [MenuItem("OfisChibi/Level/Build Demo Floor From Grid")]
        public static void Build()
        {
            rows = AssetDatabase.LoadAssetAtPath<TextAsset>(GridPath).text.Replace("\r", "").Trim('\n').Split('\n');

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                AssetDatabase.CopyAsset(TemplateScene, ScenePath); // keeps the template's camera and 2D global light
            var scene = EditorSceneManager.OpenScene(ScenePath);

            var old = GameObject.Find("Level");
            if (old != null) Object.DestroyImmediate(old);
            var level = new GameObject("Level");

            var grid = new GameObject("Grid", typeof(Grid));
            grid.transform.SetParent(level.transform, false);
            var floor = CreateTilemap(grid, "Floor", -100, null, false);
            var decor = CreateTilemap(grid, "Decor", -50, null, false);
            var walls = CreateTilemap(grid, "Walls", 0, ProjectSetup.WallsLayer, true);
            var glass = CreateTilemap(grid, "Glass", 0, ProjectSetup.GlassLayer, true);

            var props = new GameObject("Props").transform;
            props.SetParent(level.transform, false);
            var spawns = new GameObject("Spawns").transform;
            spawns.SetParent(level.transform, false);
            var characters = new GameObject("Characters").transform;
            characters.SetParent(level.transform, false);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    char c = rows[y][x];
                    var cell = new Vector3Int(x, Height - 1 - y, 0); // text rows go down, Unity Y goes up

                    if (c == '#') { walls.SetTile(cell, TileAssetFactory.Load(WallTileFor(x, y))); continue; }
                    floor.SetTile(cell, TileAssetFactory.Load(FloorTileFor(x, y))); // glass is see-through, so it needs floor too

                    if (c == 'G') { glass.SetTile(cell, TileAssetFactory.Load(IsWallish(x - 1, y) || IsWallish(x + 1, y) ? "wall_glass_h" : "wall_glass_v")); continue; }

                    if (c == '+')
                        decor.SetTile(cell, TileAssetFactory.Load(IsWallish(x - 1, y) ? "wall_doorway_h" : "wall_doorway_v"));
                    else if (PropLetters.TryGetValue(c, out var prop))
                        PlaceProp(prop.prefab, prop.width, x, y, cell, props);
                    else if (SpawnLetters.TryGetValue(c, out var spawn))
                        PlaceSpawn(spawn.name, spawn.prefab, cell, spawns, characters);
                }
            }

            SetUpAi(level.transform, grid, floor, walls, glass, characters);
            SetUpCamera(characters.Find("Player"), walls);
            GameplaySceneBuilder.Build(characters.Find("Player").gameObject);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static Tilemap CreateTilemap(GameObject grid, string name, int order, string layer, bool solid)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform, false);
            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sortingOrder = order;

            if (solid)
            {
                go.layer = LayerMask.NameToLayer(layer);
                renderer.mode = TilemapRenderer.Mode.Individual; // each wall tile sorts by Y against characters
                // One box per wall tile. (A CompositeCollider2D merge produced no geometry in the saved
                // scene in Unity 6.3, so the plain tilemap collider is used.)
                go.AddComponent<TilemapCollider2D>();
            }
            return go.GetComponent<Tilemap>();
        }

        // Picks the wall sprite from the open cells around it (3/4 view: open below = front face).
        static string WallTileFor(int x, int y)
        {
            if (IsOpen(x, y + 1)) return "wall_front_face";
            if (IsOpen(x + 1, y)) return "wall_side_left";
            if (IsOpen(x - 1, y)) return "wall_side_right";
            return "wall_top_edge";
        }

        // Props and spawns stand on the floor of the nearest floor letter.
        static string FloorTileFor(int x, int y)
        {
            char letter = NearestFloorLetter(x, y);
            var options = FloorTiles[letter];
            return options[(x * 7 + y * 13) % options.Length];
        }

        static char NearestFloorLetter(int startX, int startY)
        {
            var seen = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(startX, startY));
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (!seen.Add(p) || !InBounds(p.x, p.y) || rows[p.y][p.x] == '#') continue;
                if (FloorTiles.ContainsKey(rows[p.y][p.x])) return rows[p.y][p.x];
                queue.Enqueue(p + Vector2Int.right); queue.Enqueue(p + Vector2Int.left);
                queue.Enqueue(p + Vector2Int.up); queue.Enqueue(p + Vector2Int.down);
            }
            return '.';
        }

        static void PlaceProp(string prefabName, int width, int x, int y, Vector3Int cell, Transform parent)
        {
            // A 2-wide prop is written as one letter ('D') or two ('AA'); place it once, from its left cell.
            if (width == 2 && x > 0 && rows[y][x - 1] == rows[y][x]) return;

            var prefab = PropPrefabFactory.Load(prefabName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = new Vector3(cell.x + width / 2f, cell.y + 0.05f, 0f);
        }

        static void PlaceSpawn(string name, string prefabName, Vector3Int cell, Transform spawns, Transform characters)
        {
            var spawn = new GameObject(name);
            spawn.transform.SetParent(spawns, false);
            spawn.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.1f, 0f);

            var prefab = CharacterRigBuilder.Load(prefabName);
            if (prefab == null) return;
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, characters);
            character.name = prefabName;
            character.transform.position = spawn.transform.position;
        }

        // Adds the A* grid and the patrol routes, and connects them to the NPCs in the scene.
        static void SetUpAi(Transform level, GameObject grid, Tilemap floor, Tilemap walls, Tilemap glass, Transform characters)
        {
            var nav = grid.AddComponent<NavGrid>();
            var navSo = new SerializedObject(nav);
            navSo.FindProperty("floor").objectReferenceValue = floor;
            var blocking = navSo.FindProperty("blockingTilemaps");
            blocking.arraySize = 2;
            blocking.GetArrayElementAtIndex(0).objectReferenceValue = walls;
            blocking.GetArrayElementAtIndex(1).objectReferenceValue = glass;
            navSo.FindProperty("obstacleLayers").intValue = LayerMask.GetMask(ProjectSetup.PropsLayer, ProjectSetup.CoverLayer);
            navSo.ApplyModifiedPropertiesWithoutUndo();

            var routes = new GameObject("PatrolRoutes").transform;
            routes.SetParent(level, false);

            foreach (var loop in PatrolLoops)
            {
                var npc = characters.Find(loop.Key);
                if (npc == null) continue;

                var routeObject = new GameObject("Route_" + loop.Key);
                routeObject.transform.SetParent(routes, false);
                var route = routeObject.AddComponent<PatrolRoute>();
                var routeSo = new SerializedObject(route);
                var points = routeSo.FindProperty("points");
                points.arraySize = loop.Value.Length;
                for (int i = 0; i < loop.Value.Length; i++)
                {
                    var point = new GameObject("P" + i).transform;
                    point.SetParent(routeObject.transform, false);
                    var g = loop.Value[i];
                    point.position = new Vector3(g.x + 0.5f, Height - 1 - g.y + 0.5f, 0f);
                    points.GetArrayElementAtIndex(i).objectReferenceValue = point;
                }
                routeSo.ApplyModifiedPropertiesWithoutUndo();

                SetReference(npc.GetComponent<NpcMotor>(), "grid", nav);
                SetReference(npc.GetComponent<NpcBrain>(), "route", route);
            }
        }

        static void SetReference(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetUpCamera(Transform player, Tilemap walls)
        {
            var cam = Camera.main;
            if (cam == null || player == null) return;
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(player.position.x, player.position.y, -10f);

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            var so = new SerializedObject(follow);
            so.FindProperty("target").objectReferenceValue = player;
            so.FindProperty("levelBounds").objectReferenceValue = walls;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        static bool IsOpen(int x, int y) => InBounds(x, y) && rows[y][x] != '#' && rows[y][x] != 'G';
        static bool IsWallish(int x, int y) => InBounds(x, y) && "#G+".IndexOf(rows[y][x]) >= 0;
    }
}
