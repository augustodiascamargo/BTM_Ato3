#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Convert the delivered PBR channels to URP's metallic (R) / smoothness (A).
// Artistic textures and UVs remain the supplied originals.
public static class MuseumDeliveryMaterials
{
    public static void ApplyFinish(Material material, MuseumDeliveryAssembly.MaterialSpec spec, string outputFolder = MuseumDeliveryAssembly.Folder)
    {
        string name = material.name.ToLowerInvariant();
        string roughness = Map(spec, "roughness"), metallic = Map(spec, "metallic");
        if (name.Contains("parede") || name.Contains("pano") || name.Contains("cloth")) material.SetFloat("_Smoothness", .12f);
        if (name.Contains("gear") || name.Contains("engrenagem")) material.SetFloat("_Metallic", .65f);
        if (name.Contains("glass") && name.Contains("trim"))
        {
            material.SetFloat("_Metallic", .55f);
            material.SetFloat("_Smoothness", .4f);
        }

        // Wood051 was not delivered. Reuse the museum's own wood set, rather
        // than leaving white frames or inventing an unrelated decorative style.
        if (spec != null && spec.maps.Any(m => m.file == "Wood051_2K_Color.jpg" && string.IsNullOrEmpty(m.path)))
        {
            string folder = MuseumDeliveryAssembly.Folder + "/Textures";
            string albedo = Directory.GetFiles(folder, "*_M_wood_albedo.png").FirstOrDefault();
            string normal = Directory.GetFiles(folder, "*_M_wood_Normal.jpg").FirstOrDefault();
            roughness = Directory.GetFiles(folder, "*_M_wood_roughness.jpg").FirstOrDefault();
            material.SetTexture("_BaseMap", Load(albedo));
            material.SetColor("_BaseColor", new Color(.72f, .61f, .49f));
            material.SetTexture("_BumpMap", Load(normal));
            material.SetFloat("_BumpScale", .45f);
            material.EnableKeyword("_NORMALMAP");
        }
        if (!string.IsNullOrEmpty(roughness) || !string.IsNullOrEmpty(metallic))
        {
            material.SetTexture("_MetallicGlossMap", Pack(outputFolder, roughness, metallic, material.GetFloat("_Metallic")));
            material.SetFloat("_Smoothness", 1);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (spec != null)
            foreach (var map in spec.maps.Where(m => m.file.Contains("DirectX") || m.file.Contains("NormalDX")))
            {
                if (string.IsNullOrEmpty(map.path)) continue;
                var importer = AssetImporter.GetAtPath(map.path) as TextureImporter;
                if (importer != null && !importer.flipGreenChannel)
                { importer.flipGreenChannel = true; importer.SaveAndReimport(); }
            }
    }

    static string Map(MuseumDeliveryAssembly.MaterialSpec spec, string channel) =>
        spec?.maps.FirstOrDefault(m => !string.IsNullOrEmpty(m.path) && m.file.ToLowerInvariant().Contains(channel))?.path;
    static Texture2D Load(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace('\\', '/'));

    static Texture2D Pack(string outputFolder, string roughnessPath, string metallicPath, float fallbackMetallic)
    {
        string folder = outputFolder + "/Packed";
        Directory.CreateDirectory(folder);
        string key = Hash128.Compute(roughnessPath + "|" + metallicPath + "|" + fallbackMetallic.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToString();
        string path = folder + "/" + key + "_MetallicSmoothness.png";
        var existing = Load(path);
        if (existing != null) return existing;
        var roughness = Load(roughnessPath);
        var metallic = Load(metallicPath);
        int width = Mathf.Min(1024, Mathf.Max(roughness ? roughness.width : 1, metallic ? metallic.width : 1));
        int height = Mathf.Min(1024, Mathf.Max(roughness ? roughness.height : 1, metallic ? metallic.height : 1));
        var roughPixels = Read(roughness, width, height);
        var metalPixels = Read(metallic, width, height);
        var result = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        try
        {
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(metalPixels == null ? fallbackMetallic : metalPixels[i].r, 0, 0,
                    roughPixels == null ? .25f : 1 - roughPixels[i].r);
            result.SetPixels(pixels); result.Apply();
            File.WriteAllBytes(path, result.EncodeToPNG());
        }
        finally { Object.DestroyImmediate(result); }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 8;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return Load(path);
    }

    static Color[] Read(Texture2D texture, int width, int height)
    {
        if (!texture) return null;
        var previous = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var copy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        try
        {
            Graphics.Blit(texture, rt); RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0); copy.Apply();
            return copy.GetPixels();
        }
        finally { RenderTexture.active = previous; Object.DestroyImmediate(copy); RenderTexture.ReleaseTemporary(rt); }
    }
}
#endif
