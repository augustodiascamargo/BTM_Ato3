using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class ProjectFontAssetBuilder
{
    [MenuItem("Tools/Presentation/Generate Project Font Assets")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory("Assets/Resources/Fonts");
        CreateFont("Assets/Fonts/IMFellFrenchCanonSC/IMFellFrenchCanonSC-Regular.ttf",
            "Assets/Resources/Fonts/MenuTitleFont.asset");
        CreateFont("Assets/Fonts/AmaticSC/AmaticSC-Regular.ttf",
            "Assets/Resources/Fonts/MenuUiFont.asset");
        CreateFont("Assets/Fonts/AmaticSC/AmaticSC-Bold.ttf",
            "Assets/Resources/Fonts/MenuUiBoldFont.asset");
        CreateFont("Assets/Fonts/ShadowsIntoLightTwo/ShadowsIntoLightTwo-Regular.ttf",
            "Assets/Resources/Fonts/DialogueScriptFont.asset");

        const string backdropPath = "Assets/Resources/MenuFrameBackdrop.png";
        TextureImporter importer = AssetImporter.GetAtPath(backdropPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Project font assets and menu backdrop are ready.");
    }

    private static void CreateFont(string sourcePath, string outputPath)
    {
        Font font = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
        if (font == null)
        {
            Debug.LogError("Could not load source font: " + sourcePath);
            return;
        }

        FontEngine.InitializeFontEngine();
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null)
        {
            Debug.LogError("Could not create TextMesh Pro font asset: " + sourcePath);
            return;
        }

        AssetDatabase.DeleteAsset(outputPath);
        fontAsset.name = Path.GetFileNameWithoutExtension(outputPath);
        AssetDatabase.CreateAsset(fontAsset, outputPath);
        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 &&
            fontAsset.atlasTextures[0] != null)
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        if (fontAsset.material != null)
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        EditorUtility.SetDirty(fontAsset);
    }
}
