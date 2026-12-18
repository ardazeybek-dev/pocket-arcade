using UnityEditor;
using UnityEngine;

/// Every PNG under Resources/Art is imported as an uncompressed, non-mipmapped sprite
/// at its original size (no power-of-two rescale), so the hand-drawn art stays crisp.
public class ArtImporter : AssetPostprocessor
{
    public const string Folder = "Assets/Resources/Art";

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = assetPath.Contains("bg_layer") ? 1024 : 2048;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings);
    }

    /// Re-import the art folder so the settings above apply even if the PNGs were imported first.
    public static void ReimportAll()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
    }
}
