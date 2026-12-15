#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class MuseumTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/OfficialMuseum/Textures/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 8;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.alphaSource = TextureImporterAlphaSource.None;
    }
}

public static class MuseumTextureSetup
{
    [MenuItem("Beyond The Mirror/Museu oficial/Aplicar texturas recebidas #F8")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AssetDatabase.Refresh();
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Resources/OfficialMuseum/Materials" }))
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!material.name.StartsWith("Museu_")) continue;
            string original = material.name.Substring(6);
            if (original == "Material_026") original = "Material.026";
            if (!OfficialMuseumLayout.ApplySuppliedTexture(material, original)) continue;
            EditorUtility.SetDirty(material);
            count++;
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs/TextureUXReview");
        File.WriteAllText("Logs/TextureUXReview/materials.txt", "Materiais com texturas originais: " + count + " / 8\n");
        Debug.Log("MUSEUM_TEXTURES_APPLIED: " + count);
    }
}
#endif
