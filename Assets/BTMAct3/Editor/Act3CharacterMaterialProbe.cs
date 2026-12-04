using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

/// <summary>
/// Durante a importação dos personagens (Assets/BTMAct3/Modelos/Personagens/...), anota qual textura
/// cada material do FBX usa. O nome do material nem sempre diz a textura (ex.: "NPC2_hair" usa
/// "WhatsApp Image ....jpeg"), então a ligação vem das conexões do próprio arquivo.
/// O Act3CharacterImporter lê essas anotações para montar os materiais URP.
/// </summary>
public sealed class Act3CharacterMaterialProbe : AssetPostprocessor
{
    public const string Root = "Assets/BTMAct3/Modelos/Personagens/";
    /// <summary>Também anota os materiais do mapa do museu (Act3MuseumMap).</summary>
    public const string MuseumRoot = "Assets/BTMAct3/Modelos/Museu/";

    static bool Watched(string path) => path.StartsWith(Root) || path.StartsWith(MuseumRoot);

    public sealed class Info
    {
        public string BaseTexture;     // nome do arquivo da cor base
        public string OpacityTexture;  // nome do arquivo de opacidade (se houver)
        public string NormalTexture;   // nome do arquivo de normal map (se houver)
        public Color BaseColor = Color.white;
        public bool HasBaseColor;
    }

    /// <summary>Caminho do FBX → (nome do material → texturas usadas).</summary>
    public static readonly Dictionary<string, Dictionary<string, Info>> Found =
        new Dictionary<string, Dictionary<string, Info>>();

    void OnPreprocessModel()
    {
        if (Watched(assetPath))
            Found[assetPath] = new Dictionary<string, Info>();
    }

    void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
    {
        if (!Watched(assetPath))
            return;
        if (!Found.TryGetValue(assetPath, out var byMaterial))
            Found[assetPath] = byMaterial = new Dictionary<string, Info>();

        var info = new Info();
        var names = new List<string>();
        description.GetTexturePropertyNames(names);
        foreach (string property in names)
        {
            if (!description.TryGetProperty(property, out TexturePropertyDescription texture) || texture.texture == null && string.IsNullOrEmpty(texture.relativePath) && string.IsNullOrEmpty(texture.path))
                continue;
            string file = FileName(texture);
            if (string.IsNullOrEmpty(file))
                continue;
            string key = property.ToLowerInvariant();
            if (key.Contains("opacity") || key.Contains("transparen"))
                info.OpacityTexture ??= file;
            else if (key.Contains("normal") || key.Contains("bump"))
                info.NormalTexture ??= file;
            else if (key.Contains("base") || key.Contains("diffuse") || key.Contains("color") || key.Contains("albedo"))
                info.BaseTexture ??= file;
        }

        var colorNames = new List<string>();
        description.GetVector4PropertyNames(colorNames);
        foreach (string property in colorNames)
        {
            string key = property.ToLowerInvariant();
            if ((key == "basecolor" || key == "diffusecolor" || key == "base_color") && description.TryGetProperty(property, out Vector4 c))
            {
                info.BaseColor = new Color(c.x, c.y, c.z, 1f);
                info.HasBaseColor = true;
                break;
            }
        }
        byMaterial[description.materialName] = info;
    }

    static string FileName(TexturePropertyDescription texture)
    {
        if (texture.texture != null)
            return texture.texture.name;
        string path = !string.IsNullOrEmpty(texture.relativePath) ? texture.relativePath : texture.path;
        return string.IsNullOrEmpty(path) ? null : Path.GetFileName(path.Replace('\\', '/'));
    }
}
