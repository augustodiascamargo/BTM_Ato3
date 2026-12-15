#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class OfficialMuseumImport : AssetPostprocessor
{
    public const string ModelPath = "Assets/Resources/OfficialMuseum/MuseuOficial.fbx";

    void OnPreprocessModel()
    {
        if (assetPath != ModelPath) return;
        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.addCollider = false;
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }

    public static void Inspect()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var instance = Object.Instantiate(model);
        var lines = instance.GetComponentsInChildren<MeshRenderer>().Select(r =>
            r.name + " | " + r.bounds.min.ToString("F3") + " -> " + r.bounds.max.ToString("F3") + " | " +
            string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null")));
        Directory.CreateDirectory("Logs/OfficialMuseum");
        File.WriteAllLines("Logs/OfficialMuseum/unity_meshes.txt", lines);
        Object.DestroyImmediate(instance);
        Debug.Log("OFFICIAL_MUSEUM_IMPORT_OK");
    }
}
#endif
