#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class FactoryDeliveryImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(FactoryDeliverySetup.Folder + "/", StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FactoryDeliverySetup.Folder + "/Textures/", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        string name = Path.GetFileName(assetPath);
        if (name.StartsWith("normal_", StringComparison.Ordinal))
            importer.textureType = TextureImporterType.NormalMap;
        importer.mipmapEnabled = true;
        importer.anisoLevel = 8;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}

public static class FactoryDeliverySetup
{
    public const string Folder = "Assets/Resources/OfficialFactory";

    [Serializable] class Delivery { public Part[] parts; }
    [Serializable] class Part { public string model; public Surface[] materials; }
    [Serializable] class Surface
    {
        public string name, source, color, normal, emission;
        public Color tint;
        public float metallic;
    }

    [MenuItem("Beyond The Mirror/Fábrica/Preparar materiais recebidos")]
    public static void Prepare()
    {
        AssetDatabase.Refresh();
        var delivery = JsonUtility.FromJson<Delivery>(File.ReadAllText(Folder + "/delivery.json"));
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("Shader URP Lit da fábrica indisponível.");
        string materialFolder = Folder + "/Materials";
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder(Folder, "Materials");
        foreach (var part in delivery.parts)
        {
            string path = Folder + "/" + part.model + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new FileNotFoundException("Modelo da fábrica ausente.", path);
            foreach (var surface in part.materials)
            {
                string materialPath = materialFolder + "/" + surface.name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (!material)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                var color = Load(surface.color);
                var normal = Load(surface.normal);
                var emission = Load(surface.emission);
                material.SetTexture("_BaseMap", color);
                material.SetColor("_BaseColor", color ? Color.white : surface.tint);
                material.SetTexture("_BumpMap", normal);
                if (normal) material.EnableKeyword("_NORMALMAP");
                else material.DisableKeyword("_NORMALMAP");
                material.SetTexture("_EmissionMap", emission);
                material.SetColor("_EmissionColor", emission ? new Color(1.8f, 1.25f, .82f) : Color.black);
                if (emission) material.EnableKeyword("_EMISSION");
                else material.DisableKeyword("_EMISSION");
                material.SetFloat("_Metallic", surface.metallic);
                material.SetFloat("_Smoothness", .24f);
                EditorUtility.SetDirty(material);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), surface.name), material);
            }
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0 || renderers.SelectMany(renderer => renderer.sharedMaterials)
                .Any(material => !material || material.shader != shader))
                throw new InvalidDataException("Materiais da fábrica não configurados em " + path);
            Debug.Log($"FACTORY_ART_READY {part.model} {renderers.Length}");
        }
        AssetDatabase.SaveAssets();
    }

    static Texture2D Load(string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + file);
        if (!texture) throw new FileNotFoundException("Textura da fábrica ausente.", file);
        return texture;
    }
}
#endif
