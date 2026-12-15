using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

public sealed class Act3CharacterMaterialProbe : AssetPostprocessor
{
    public const string Root = "Assets/BTMAct3/Modelos/Personagens/";
    public const string MuseumRoot = "Assets/BTMAct3/Modelos/Museu/";

    static bool Watched(string path) => path.StartsWith(Root) || path.StartsWith(MuseumRoot);

    public sealed class Info
    {
        public string BaseTexture;
        public string OpacityTexture;
        public string NormalTexture;
        public Color BaseColor = Color.white;
        public bool HasBaseColor;
    }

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
