using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class Act2FactoryMapBuilder
{
    public const string Model = "Assets/BTMAct2/Areas/Area02_SetorIndustrial/Models/FabricaTextil.fbx";
    public const string TextureFolder = "Assets/BTMAct2/Areas/Area02_SetorIndustrial/Textures";
    public const string PrefabPath = "Assets/BTMAct2/Resources/Act2/FabricaTextil.prefab";
    const string Act3Materials = "Assets/BTMAct3/Materials/Mapa/";

    static readonly Dictionary<string, string> Remaps = new Dictionary<string, string>
    {
        ["openPBR_shader3"] = "@Parede_Fabrica",
        ["openPBR_shader1"] = "@Teto_Fabrica",
        ["standardSurface4"] = "standardSurface25",
        ["standardSurface5"] = "standardSurface25",
        ["openPBR_shader2"] = "standardSurface25",
        ["Default_Material"] = "standardSurface25",
    };

    const string MaterialFolder = "Assets/BTMAct2/Areas/Area02_SetorIndustrial/Materials";

    static Material Plain(string name)
    {
        Directory.CreateDirectory(MaterialFolder);
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        bool wall = name.StartsWith("Parede");
        material.SetColor("_BaseColor", wall ? new Color(0.56f, 0.52f, 0.46f) : new Color(0.24f, 0.22f, 0.2f));
        material.SetFloat("_Smoothness", 0.12f);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    [MenuItem("Beyond The Mirror/Ato 2/Montar mapa da fábrica (Segunda Parte)", priority = 1)]
    public static void Build()
    {
        if (!(AssetImporter.GetAtPath(Model) is ModelImporter importer))
        {
            Debug.LogError("Mapa da fábrica não encontrado: " + Model);
            return;
        }
        bool dirty = false;
        if (importer.globalScale != 10f) { importer.globalScale = 10f; dirty = true; }
        if (!importer.isReadable) { importer.isReadable = true; dirty = true; }
        if (importer.animationType != ModelImporterAnimationType.None) { importer.animationType = ModelImporterAnimationType.None; dirty = true; }
        if (importer.importAnimation || importer.importCameras || importer.importLights)
        { importer.importAnimation = false; importer.importCameras = false; importer.importLights = false; dirty = true; }
        if (!Directory.Exists(TextureFolder) || Directory.GetFiles(TextureFolder).Length == 0)
        {
            Directory.CreateDirectory(TextureFolder);
            importer.ExtractTextures(TextureFolder);
            AssetDatabase.Refresh();
        }
        foreach (var pair in Remaps)
        {
            var material = pair.Value.StartsWith("@") ? Plain(pair.Value.Substring(1))
                : AssetDatabase.LoadAssetAtPath<Material>(Act3Materials + pair.Value + ".mat");
            if (material == null) { Debug.LogWarning("Material do Ato 3 ausente: " + pair.Value); continue; }
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), material);
            dirty = true;
        }
        if (dirty) importer.SaveAndReimport();

        var root = new GameObject("Fabrica_Textil");
        var map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        map.transform.SetParent(root.transform, false);
        map.transform.localPosition = new Vector3(0f, -0.28f, 0f);
        int colliders = 0;
        foreach (MeshFilter filter in map.GetComponentsInChildren<MeshFilter>(true))
        {
            Renderer renderer = filter.GetComponent<Renderer>();
            if (filter.sharedMesh == null || renderer == null) continue;
            Vector3 size = renderer.bounds.size;
            if (Mathf.Max(size.x, size.y, size.z) < 0.25f) continue;
            if (System.Text.RegularExpressions.Regex.IsMatch(filter.name, "^[LR][0-9]+$")) continue;
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            filter.gameObject.isStatic = true;
            colliders++;
        }

        var block = new GameObject("Bloqueio_Escada", typeof(BoxCollider));
        block.transform.SetParent(root.transform, false);
        block.transform.localPosition = new Vector3(-44.6f, 2f, -13f);
        block.GetComponent<BoxCollider>().size = new Vector3(4.4f, 4f, 1.9f);
        block.layer = 2;

        var lights = new GameObject("Luzes").transform;
        lights.SetParent(root.transform, false);
        foreach (Vector3 p in Act2FactoryLamps.Points)
        {
            var go = new GameObject("Luz_Quente", typeof(Light));
            go.transform.SetParent(lights, false);
            go.transform.localPosition = p;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.78f, 0.5f);
            light.intensity = 3f; light.range = 10f; light.shadows = LightShadows.None;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("ACT2_FACTORY_MAP_OK: " + colliders + " colisores, prefab em " + PrefabPath);
    }
}
