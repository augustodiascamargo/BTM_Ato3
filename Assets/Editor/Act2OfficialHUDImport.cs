using UnityEditor;
public sealed class Act2OfficialHUDImport : AssetPostprocessor
{
    [InitializeOnLoadMethod]
    private static void RefreshExisting()
    {
        EditorApplication.delayCall += () => {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/BTMAct2/Resources/OfficialHUD" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer != null && (!importer.isReadable || importer.mipmapEnabled || importer.maxTextureSize != 4096))
                {
                    importer.isReadable = true; importer.mipmapEnabled = false; importer.maxTextureSize = 4096;
                    importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true; importer.SaveAndReimport();
                }
            }
        };
    }
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/OfficialHUD/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default; importer.isReadable = true;
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
