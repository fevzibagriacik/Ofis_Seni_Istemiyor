using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace OfisChibi.EditorTools
{
    // Makes one Tile asset per sliced sprite, so the tiles can be painted with the Tile Palette.
    public static class TileAssetFactory
    {
        public const string TileFolder = "Assets/Art/tiles/Tiles";

        [MenuItem("OfisChibi/Art/Create Tile Assets")]
        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder(TileFolder))
                AssetDatabase.CreateFolder("Assets/Art/tiles", "Tiles");

            CreateFromSheet(TileSheetSlicer.FloorSheet);
            CreateFromSheet(TileSheetSlicer.WallSheet);
            AssetDatabase.SaveAssets();
        }

        public static Tile Load(string tileName) =>
            AssetDatabase.LoadAssetAtPath<Tile>($"{TileFolder}/{tileName}.asset");

        static void CreateFromSheet(string sheetPath)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>();
            foreach (var sprite in sprites)
            {
                string path = $"{TileFolder}/{sprite.name}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }

                tile.sprite = sprite;
                tile.colliderType = BlocksMovement(sprite.name) ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
            }
        }

        // Walls and glass block movement; floors and doorway frames do not.
        static bool BlocksMovement(string tileName) =>
            tileName.StartsWith("wall_") && !tileName.StartsWith("wall_doorway");
    }
}
