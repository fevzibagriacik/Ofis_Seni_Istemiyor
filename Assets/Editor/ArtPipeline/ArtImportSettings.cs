using UnityEditor;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Default import settings for the art Antigravity delivers into Assets/Art.
    // Runs only on the first import of a file, so later Inspector tweaks are kept.
    public class ArtImportSettings : AssetPostprocessor
    {
        public const float PixelsPerUnit = 128f;

        // Character parts sit on a shared 256 px canvas; the feet are at y = 236 (from the top).
        static readonly Vector2 CharacterFeetPivot = new Vector2(0.5f, 20f / 256f);

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;

            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;

            if (assetPath.Contains("/tiles/"))
            {
                // Sheets are cut into cells by TileSheetSlicer.
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }
            else if (assetPath.Contains("/characters/"))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = CharacterFeetPivot;
            }
            else if (assetPath.Contains("/props/"))
            {
                // Bottom-center pivot: sorting by Y uses the point where the object touches the floor.
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            }
            else if (assetPath.Contains("/hud/"))
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = NineSliceBorder(assetPath);
            }

            importer.SetTextureSettings(settings);
        }

        // Border order is (left, bottom, right, top). Values come from teslim/001/README.md.
        static Vector4 NineSliceBorder(string path)
        {
            if (path.Contains("hud_panel_9slice")) return new Vector4(24, 24, 24, 24);
            if (path.Contains("hud_speech_9slice")) return new Vector4(24, 24, 24, 24); // teslim/002
            if (path.Contains("hud_btn_")) return new Vector4(20, 24, 20, 20);
            return Vector4.zero;
        }
    }
}
