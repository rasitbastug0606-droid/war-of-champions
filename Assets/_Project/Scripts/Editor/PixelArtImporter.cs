using UnityEditor;
using UnityEngine;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// Pixel-Art-Standard für alle neuen Bilder unter Assets/_Project/Art:
    /// scharf (Point-Filter), ohne Kompression, ohne Mipmaps, 16 Pixel pro Einheit.
    /// Greift nur beim ersten Import, spätere Handänderungen im Inspector bleiben erhalten.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/_Project/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder)) return;
            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ProjectSetup.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }
    }
}
