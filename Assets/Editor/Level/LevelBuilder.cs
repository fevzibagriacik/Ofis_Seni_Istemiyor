using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using OfisChibi.AI;
using OfisChibi.AI.Pathfinding;
using OfisChibi.CameraRig;
using OfisChibi.Gameplay;

namespace OfisChibi.EditorTools
{
    // Level import tool: reads an ASCII floor plan from Antigravity (Assets/Level/*.txt) and paints it
    // into real Tilemaps in the level's scene. After that the level can be edited by hand with the
    // Tile Palette; running this again rebuilds the "Level" object from the text.
    public static class LevelBuilder
    {
        const string TemplateScene = "Assets/Scenes/SampleScene.unity";

        // Everything that differs between Kat 1 and Kat 2.
        public class LevelDefinition
        {
            public string GridPath, ScenePath, NextScene, WonText;
            public string GoalPrefab;       // what 'Z' is
            public string ElevatorPrefab;   // what 'A' is: the exit (Kat 1) or just the arrival door (Kat 2)
            public Dictionary<string, Vector2Int[]> PatrolLoops;
        }

        // Kat 1 · open office (teslim/001/map/map_grid.md). Win text = Kat 1 interstitial from teslim/002.
        public static readonly LevelDefinition Kat1 = new LevelDefinition
        {
            GridPath = "Assets/Level/demo_floor_grid.txt",
            ScenePath = "Assets/Scenes/DemoFloor.unity",
            NextScene = "Kat2",
            WonText = "İlk imza tamam. Asansör nedense yukarı çıkıyor...",
            GoalPrefab = "GoalForm",
            ElevatorPrefab = "Elevator",
            PatrolLoops = new Dictionary<string, Vector2Int[]>
            {
                { "Micromanager", Loop((11, 9), (11, 4), (17, 4), (17, 13), (11, 13)) },
                { "HR", Loop((24, 10), (26, 10), (26, 15), (21, 15), (21, 10)) },
            },
        };

        // Kat 2 · management floor (teslim/002/map/kat2_grid.md). The real ending.
        public static readonly LevelDefinition Kat2 = new LevelDefinition
        {
            GridPath = "Assets/Level/kat2_grid.txt",
            ScenePath = "Assets/Scenes/Kat2.unity",
            NextScene = "",
            WonText = "Staj onaylandı! Kadroya girmeden, sandalye olmadan kaçtın.",
            GoalPrefab = "GoalStamp",
            ElevatorPrefab = "ElevatorArrival",
            PatrolLoops = new Dictionary<string, Vector2Int[]>
            {
                { "Micromanager", Loop((9, 9), (20, 9), (20, 14), (9, 14)) },
                { "Micromanager2", Loop((10, 19), (19, 19), (19, 17), (15, 17), (15, 19)) },
                { "HR", Loop((20, 10), (31, 10), (31, 17), (23, 17), (23, 10)) },
            },
        };

        // Floor letters and the tiles they use.
        static readonly Dictionary<char, string[]> FloorTiles = new Dictionary<char, string[]>
        {
            { '.', new[] { "floor_carpet_a", "floor_carpet_a", "floor_carpet_a", "floor_carpet_b", "floor_carpet_c" } },
            { 'k', new[] { "floor_kitchen_a", "floor_kitchen_b" } },
            { 'm', new[] { "floor_meeting_wood" } },
            { 'l', new[] { "floor_lobby_marble" } },
            { 'f', new[] { "floor_copyroom_tile" } },
        };

        // Prop letters -> prefab name and width in tiles ('Z' and 'A' depend on the level).
        static readonly Dictionary<char, (string prefab, int width)> PropLetters = new Dictionary<char, (string, int)>
        {
            { 'B', ("Cabinet", 1) }, { 'T', ("Plant", 1) }, { 'S', ("Chair", 1) }, { 'U', ("Trash", 1) },
            { 'D', ("Desk", 2) }, { 'K', ("CoffeeMachine", 1) }, { 'W', ("Microwave", 1) }, { 'F', ("Copier", 1) },
            { 'c', ("CoffeeCup", 1) }, { 'e', ("ExcuseNote", 1) },
            { 'R', ("AssetTagChair", 1) }, { 'V', ("SecurityButton", 1) }, { 'X', ("SecurityDoor", 1) }, { 'E', ("EmergencyExit", 2) },
        };

        // Spawn letters -> marker name and the character prefab placed there.
        static readonly Dictionary<char, (string name, string prefab)> SpawnLetters = new Dictionary<char, (string, string)>
        {
            { 'P', ("Spawn_Player", "Player") },
            { 'M', ("Spawn_Micromanager", "Micromanager") },
            { 'H', ("Spawn_HR", "HR") },
        };

        static string[] rows;
        static int Width => rows[0].Length;
        static int Height => rows.Length;

        [MenuItem("OfisChibi/Level/Build Both Floors From Grids")]
        public static void BuildAll()
        {
            Build(Kat1);
            Build(Kat2);
        }

        public static void Build(LevelDefinition def)
        {
            rows = AssetDatabase.LoadAssetAtPath<TextAsset>(def.GridPath).text.Replace("\r", "").Trim('\n').Split('\n');

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(def.ScenePath) == null)
                AssetDatabase.CopyAsset(TemplateScene, def.ScenePath); // keeps the template's camera and 2D global light
            var scene = EditorSceneManager.OpenScene(def.ScenePath);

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

            var letters = new Dictionary<char, (string prefab, int width)>(PropLetters)
            {
                ['Z'] = (def.GoalPrefab, 1),
                ['A'] = (def.ElevatorPrefab, 2),
            };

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
                    else if (letters.TryGetValue(c, out var prop))
                        PlaceProp(prop.prefab, prop.width, x, y, cell, props);
                    else if (SpawnLetters.TryGetValue(c, out var spawn))
                        PlaceSpawn(spawn.name, spawn.prefab, cell, spawns, characters);
                }
            }

            ConnectSecurityButtons(props);
            SetUpAi(level.transform, grid, floor, walls, glass, characters, def);
            SetUpCamera(characters.Find("Player"), walls);
            GameplaySceneBuilder.Build(characters.Find("Player").gameObject, def.NextScene, def.WonText);
            EditorSceneManager.SaveScene(scene);
        }

        static Vector2Int[] Loop(params (int x, int y)[] points)
        {
            var loop = new Vector2Int[points.Length];
            for (int i = 0; i < points.Length; i++) loop[i] = new Vector2Int(points[i].x, points[i].y);
            return loop;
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

        // Auto-tiling from teslim/002/tiles/tiles_index.md: look at the 4 neighbours (N, S, E, W) and pick
        // the piece that connects to exactly those. Glass and the security door count as wall (they sit in
        // wall lines); a doorway does not, so the wall next to it gets an end cap.
        static string WallTileFor(int x, int y)
        {
            bool n = Connects(x, y - 1), s = Connects(x, y + 1), e = Connects(x + 1, y), w = Connects(x - 1, y);
            int count = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);

            switch (count)
            {
                case 4: return "wall_cross";
                case 3:
                    if (!n) return "wall_t_down";
                    if (!s) return "wall_t_up";
                    if (!w) return "wall_t_right";
                    return "wall_t_left";
                case 2:
                    if (e && w) return "wall_h";
                    if (n && s) return "wall_v";
                    if (e && s) return "wall_corner_tl";
                    if (w && s) return "wall_corner_tr";
                    if (e && n) return "wall_corner_bl";
                    return "wall_corner_br";
                case 1:
                    if (e) return "wall_end_left";
                    if (w) return "wall_end_right";
                    if (s) return "wall_end_top";
                    return "wall_end_bottom";
                default: return "wall_pillar";
            }
        }

        static bool Connects(int x, int y) => InBounds(x, y) && "#GX".IndexOf(rows[y][x]) >= 0;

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
            // A 2-wide prop is written as one letter ('D') or two ('AA', 'EE'); place it once, from its left cell.
            if (width == 2 && x > 0 && rows[y][x - 1] == rows[y][x]) return;

            var prefab = PropPrefabFactory.Load(prefabName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = new Vector3(cell.x + width / 2f, cell.y + 0.05f, 0f);
        }

        // Kat 2: every wall button opens the security door of its floor.
        static void ConnectSecurityButtons(Transform props)
        {
            var door = props.GetComponentInChildren<SecurityDoor>();
            foreach (var button in props.GetComponentsInChildren<SecurityButton>())
                GameplayAssetsFactory.Set(button, "door", door);
        }

        // A second 'M' in the same plan becomes "Micromanager2", and so on.
        static void PlaceSpawn(string name, string prefabName, Vector3Int cell, Transform spawns, Transform characters)
        {
            string objectName = prefabName;
            for (int i = 2; characters.Find(objectName) != null; i++) objectName = prefabName + i;

            var spawn = new GameObject(name + objectName.Substring(prefabName.Length));
            spawn.transform.SetParent(spawns, false);
            spawn.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.1f, 0f);

            var prefab = CharacterRigBuilder.Load(prefabName);
            if (prefab == null) return;
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, characters);
            character.name = objectName;
            character.transform.position = spawn.transform.position;
        }

        // Adds the A* grid and the patrol routes, and connects them to the NPCs in the scene.
        static void SetUpAi(Transform level, GameObject grid, Tilemap floor, Tilemap walls, Tilemap glass, Transform characters, LevelDefinition def)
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

            foreach (var loop in def.PatrolLoops)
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

                GameplayAssetsFactory.Set(npc.GetComponent<NpcMotor>(), "grid", nav);
                GameplayAssetsFactory.Set(npc.GetComponent<NpcBrain>(), "route", route);
            }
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
        static bool IsWallish(int x, int y) => InBounds(x, y) && "#G+X".IndexOf(rows[y][x]) >= 0;
    }
}
