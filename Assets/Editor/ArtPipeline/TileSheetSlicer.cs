using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Cuts the 128 px tile sheets into named sprites. Floor names follow teslim/001/tiles/tiles_index.md,
    // wall names the renewed set in teslim/002/tiles/tiles_index.md (5 x 6 cells).
    public static class TileSheetSlicer
    {
        public const int CellSize = 128;
        public const string FloorSheet = "Assets/Art/tiles/tiles_floor.png";
        public const string WallSheet = "Assets/Art/tiles/tiles_wall.png";

        static readonly string[] FloorNames =
        {
            "floor_carpet_a", "floor_carpet_b", "floor_carpet_c", "floor_kitchen_a",
            "floor_kitchen_b", "floor_meeting_wood", "floor_lobby_marble", "floor_copyroom_tile",
        };

        static readonly string[] WallNames =
        {
            "wall_h", "wall_v", "wall_front", "wall_center", "wall_pillar",
            "wall_corner_tl", "wall_corner_tr", "wall_corner_bl", "wall_corner_br", "wall_cross",
            "wall_inner_tl", "wall_inner_tr", "wall_inner_bl", "wall_inner_br", "wall_front_end_l",
            "wall_t_down", "wall_t_up", "wall_t_right", "wall_t_left", "wall_front_end_r",
            "wall_end_left", "wall_end_right", "wall_end_top", "wall_end_bottom", "wall_glass_h",
            "wall_doorway_h", "wall_doorway_v", "wall_glass_v", "wall_side_left", "wall_side_right",
        };

        [MenuItem("OfisChibi/Art/Slice Tile Sheets")]
        public static void SliceAll()
        {
            Slice(FloorSheet, 4, 2, FloorNames);
            Slice(WallSheet, 5, 6, WallNames);
        }

        static void Slice(string path, int columns, int rows, string[] names)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // Already sliced: keep the existing sprite IDs so tiles that use them do not break.
            if (provider.GetSpriteRects().Length == names.Length) return;

            var rects = new List<SpriteRect>();
            var ids = new List<SpriteNameFileIdPair>();
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < columns; col++)
                {
                    var rect = new SpriteRect
                    {
                        name = names[row * columns + col],
                        spriteID = GUID.Generate(),
                        // Sheet rows count from the top; Unity rects count from the bottom.
                        rect = new Rect(col * CellSize, (rows - 1 - row) * CellSize, CellSize, CellSize),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                    };
                    rects.Add(rect);
                    ids.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
                }
            }

            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(ids);
            provider.Apply();
            importer.SaveAndReimport();
        }
    }
}
