using UnityEditor;

/// <summary>
/// Portraits under Resources/Portraits are drawn as crisp UI images with a transparent
/// background, so import them without mipmaps or compression and keep the alpha.
/// </summary>
public sealed class PortraitImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Portraits/")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        // Keep the real pixel size; the default would squash it into a power-of-two square.
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.filterMode = UnityEngine.FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
    }
}
