using UnityEditor;
using UnityEngine;

// Resources/Art altindaki PNG'leri pixel art sprite olarak iceri alir: 16 px = 1 birim, Point filtre, sikistirma yok.
public class ArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Art/")) return;
        var ti = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        ti.textureType = TextureImporterType.Sprite;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMode = (int)SpriteImportMode.Single;
        s.spritePixelsPerUnit = 16;
        s.filterMode = FilterMode.Point;
        s.spriteMeshType = SpriteMeshType.FullRect;
        bool bl = n.StartsWith("t_") || n.StartsWith("bg_") || n == "merdiven" || n == "korkuluk";
        bool center = n.StartsWith("ui_") || n.StartsWith("por_") || n.StartsWith("sifre") || n == "toz" || n == "mazeret" || n.StartsWith("atas");
        s.spriteAlignment = (int)(bl ? SpriteAlignment.BottomLeft : center ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
        s.spriteBorder = n.StartsWith("ui_") ? new Vector4(4, 4, 4, 4) : Vector4.zero;
        s.wrapMode = n.StartsWith("bg_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        s.mipmapEnabled = false;
        s.alphaIsTransparency = true;
        ti.SetTextureSettings(s);
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
    }
}
