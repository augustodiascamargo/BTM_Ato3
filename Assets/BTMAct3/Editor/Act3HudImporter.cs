using UnityEditor;
using UnityEngine;

/// <summary>
/// Importa as artes do HUD (Assets/BTMAct3/Resources/HUD) como Sprites de UI.
/// Caixas e caixas de diálogo ganham bordas de 9-slice para esticar sem deformar a moldura.
/// </summary>
public sealed class Act3HudImporter : AssetPostprocessor
{
    const string Folder = "Assets/BTMAct3/Resources/HUD/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder))
            return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.isReadable = false;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; // necessário para 9-slice
        settings.spritePixelsPerUnit = 100f;
        importer.SetTextureSettings(settings);

        // Bordas (esquerda, baixo, direita, cima) em pixels da imagem original.
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Vector4 border = file switch
        {
            "Caixa_Grande" => new Vector4(150, 150, 150, 150),
            "Caixa_Media" => new Vector4(150, 150, 150, 150),
            "Caixa_Pequena" => new Vector4(140, 140, 140, 140),
            
            
            _ => Vector4.zero
        };
        importer.spriteBorder = border;
    }
}
