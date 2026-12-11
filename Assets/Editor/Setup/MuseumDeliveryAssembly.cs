#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class MuseumDeliveryImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        bool bathroom = assetPath.StartsWith(A1BathroomPreparation.Folder + "/");
        if (!bathroom && !assetPath.StartsWith(MuseumDeliveryAssembly.Folder + "/") && !assetPath.StartsWith(A1SecurityRoomPreparation.Folder + "/")) return;
        var importer = (ModelImporter)assetImporter;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        // The museum builds its navigation from these mesh colliders in the player.
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(MuseumDeliveryAssembly.Folder + "/Textures/") && !assetPath.StartsWith(A1SecurityRoomPreparation.Folder + "/Textures/") && !assetPath.StartsWith(A1BathroomPreparation.Folder + "/Textures/")) return;
        var importer = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        bool normal = name.Contains("normal");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.flipGreenChannel = normal && (name.Contains("directx") || name.Contains("normaldx"));
        importer.sRGBTexture = !normal && !name.Contains("roughness") && !name.Contains("metallic");
        importer.mipmapEnabled = true;
        importer.anisoLevel = 8;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}

[InitializeOnLoad]
public static class MuseumDeliveryAssembly
{
    public const string Folder = "Assets/Art/Museum20261130";
    public const string Output = "Logs/Museum20261130";
    internal const string NurbsNode = "nurbsCube2/bottomnurbsCube1";
    internal const string NurbsAsset = Folder + "/Geometry/BottomNurbsCube.fbx";
    [Serializable] public class Delivery { public Part[] parts; public string[] missing; }
    [Serializable] public class Part { public string id; public string model; public MaterialSpec[] materials; }
    [Serializable] public class MaterialSpec { public string name; public Map[] maps; }
    [Serializable] public class Map { public string slot; public string file; public string path; }
    [Serializable] public class MeshInfo { public string name; public string path; public Vector3 min; public Vector3 max; public string[] materials; public int vertices; }
    [Serializable] public class Inspection { public string part; public Vector3 min; public Vector3 max; public MeshInfo[] meshes; }

    static MuseumDeliveryAssembly() => EditorApplication.update += CheckRequest;
    static void CheckRequest()
    {
        string action = File.Exists(Output + "/assemble.request") ? "assemble" : "inspect";
        string request = Output + "/" + action + ".request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
        File.Copy(request, Output + "/" + action + ".running", true);
        File.Delete(request);
        try { if (action == "assemble") Assemble(); else Inspect(); File.WriteAllText(Output + "/" + action + ".done", "PASS"); }
        catch (Exception e) { File.WriteAllText(Output + "/" + action + ".done", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Beyond The Mirror/Museu recebido/Recriar o mapa anterior nas três cenas")]
    public static void Assemble()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve a cena e saia do Play antes de montar.");
        Directory.CreateDirectory(Output + "/BeforeMayaFidelity");
        foreach (string path in new[] { "Assets/Resources/OfficialMuseum/MuseuCompletoFonte.prefab", "Assets/Resources/OfficialMuseum/MuseuJogavel.prefab", "Assets/Scenes/A1_Museu_Turno.unity", "Assets/Scenes/A1_Museu_Infiltracao.unity", "Assets/Scenes/A1_Museu_Desfecho.unity" })
        {
            string backup = Output + "/BeforeMayaFidelity/" + Path.GetFileName(path);
            if (File.Exists(path) && !File.Exists(backup)) File.Copy(path, backup);
        }
        var previous = EditorSceneManager.GetSceneManagerSetup();
        var delivery = JsonUtility.FromJson<Delivery>(File.ReadAllText(Folder + "/delivery.json"));
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var part = delivery.parts.Single(p => p.id == "Part1");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(part.model);
            if (model == null) throw new FileNotFoundException("FBX do primeiro ato não encontrado.", part.model);
            var root = new GameObject("Museu_Primeiro_Ato_Fonte");
            var first = UnityEngine.Object.Instantiate(model, root.transform);
            first.name = part.id;
            RestoreAuthoredNurbs(first.transform);
            ApplyMaterials(first, part);
            if (!AuthoredHierarchyMatches(model.transform, first.transform))
                throw new InvalidDataException("A montagem alterou a hierarquia, a malha ou a visibilidade do Maya.");

            if (!PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/OfficialMuseum/MuseuCompletoFonte.prefab"))
                throw new IOException("Não foi possível gravar a fonte do museu.");
            var bounds = first.GetComponentsInChildren<Renderer>().First().bounds;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
            Capture(root, bounds, Output + "/MuseuPrimeiroAto_top.png", true);
            Capture(root, bounds, Output + "/MuseuPrimeiroAto_perspective.png", false);
            File.WriteAllText(Output + "/assembly.txt", "Fonte: Primeiro Atoo.fbx\nTexturas ausentes: " + string.Join(", ", delivery.missing));
            UnityEngine.Object.DestroyImmediate(root);
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        OfficialMuseumPreparation.PrepareLegacy();
        AssetDatabase.SaveAssets();
        Debug.Log("MUSEUM_DELIVERY_ASSEMBLED");
    }

    [MenuItem("Beyond The Mirror/Museu recebido/Inspecionar a malha do primeiro ato")]
    public static void Inspect()
    {
        if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve a cena antes da inspeção.");
        Directory.CreateDirectory(Output);
        var delivery = JsonUtility.FromJson<Delivery>(File.ReadAllText(Folder + "/delivery.json"));
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (var part in delivery.parts.Where(p => p.id == "Part1"))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(part.model);
            if (asset == null) throw new Exception("Missing model " + part.model);
            var instance = UnityEngine.Object.Instantiate(asset);
            instance.name = part.id;
            ApplyMaterials(instance, part);
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var inspection = new Inspection { part = part.id, min = bounds.min, max = bounds.max,
                meshes = renderers.Select(r => new MeshInfo { name = r.name, path = AnimationUtility.CalculateTransformPath(r.transform, instance.transform), min = r.bounds.min, max = r.bounds.max, materials = r.sharedMaterials.Select(m => m ? m.name : "null").ToArray(), vertices = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh.vertexCount : 0 }).ToArray() };
            File.WriteAllText(Output + "/" + part.id + ".json", JsonUtility.ToJson(inspection, true));
            Capture(instance, bounds, Output + "/" + part.id + "_top.png", true);
            Capture(instance, bounds, Output + "/" + part.id + "_perspective.png", false);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("MUSEUM_DELIVERY_INSPECTED");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
    }

    internal static bool AuthoredHierarchyMatches(Transform source, Transform model, Transform collectedNecklace = null,
        Transform openSecurityDoor = null, bool serviceOpenings = false, Transform[] exhibitReplacements = null)
    {
        Vector3 expectedPosition = source.localPosition;
        if (serviceOpenings && A1MuseumServiceRooms.IsRaisedHallCamera(model))
            expectedPosition += model.parent.InverseTransformVector(Vector3.up * A1MuseumServiceRooms.HallCameraLift);
        int addedExhibits = exhibitReplacements?.Count(exhibit => exhibit.parent == model) ?? 0;
        if (source.childCount + addedExhibits != model.childCount || (expectedPosition - model.localPosition).sqrMagnitude > 1e-8f ||
            Quaternion.Angle(source.localRotation, model.localRotation) > .01f || source.localScale != model.localScale)
            return false;
        bool expectedActive = source.gameObject.activeSelf && model != collectedNecklace && model != openSecurityDoor &&
            (!serviceOpenings || !A1MuseumServiceRooms.IsOriginalBathroomDoor(model));
        if (model.gameObject.activeSelf != expectedActive) return false;
        var sourceMesh = source.GetComponent<MeshFilter>();
        var modelMesh = model.GetComponent<MeshFilter>();
        var sourceRenderer = source.GetComponent<MeshRenderer>();
        var modelRenderer = model.GetComponent<MeshRenderer>();
        if (sourceMesh == null && source.name == "bottomnurbsCube1" &&
            source.parent != null && source.parent.name == "nurbsCube2")
        {
            if (modelMesh == null || AssetDatabase.GetAssetPath(modelMesh.sharedMesh) != NurbsAsset ||
                modelRenderer == null || !modelRenderer.enabled)
                return false;
        }
        else
        {
            if ((sourceMesh != null) != (modelMesh != null) ||
                (sourceRenderer != null) != (modelRenderer != null))
                return false;
            bool replacedExhibit = exhibitReplacements?.Any(exhibit => model.IsChildOf(exhibit.parent)) ?? false;
            bool expectedVisible = sourceRenderer != null && sourceRenderer.enabled && !replacedExhibit &&
                (!serviceOpenings || !A1MuseumServiceRooms.IsReplacedWall(model));
            if (sourceMesh != null && sourceMesh.sharedMesh != modelMesh.sharedMesh ||
                sourceRenderer != null && expectedVisible != modelRenderer.enabled)
                return false;
        }
        for (int i = 0; i < source.childCount; i++)
        {
            var sourceChild = source.GetChild(i);
            var modelChild = model.GetChild(i);
            if (sourceChild.name != modelChild.name ||
                !AuthoredHierarchyMatches(sourceChild, modelChild, collectedNecklace, openSecurityDoor, serviceOpenings, exhibitReplacements))
                return false;
        }
        return true;
    }

    static void RestoreAuthoredNurbs(Transform model)
    {
        // Unity imports the transform but skips the NURBS surface. Maya only
        // tessellates this planar surface, retaining the original hierarchy.
        var surface = model.Find(NurbsNode);
        if (surface == null) throw new InvalidDataException("Superfície do Maya ausente na hierarquia do FBX.");
        if (surface.GetComponent<MeshFilter>() != null) return;
        var tessellated = AssetDatabase.LoadAssetAtPath<GameObject>(NurbsAsset);
        if (tessellated == null) throw new FileNotFoundException("Superfície convertida pelo Maya não encontrada.", NurbsAsset);
        var geometry = tessellated.GetComponentInChildren<MeshFilter>(true);
        surface.gameObject.AddComponent<MeshFilter>().sharedMesh = geometry.sharedMesh;
        surface.gameObject.AddComponent<MeshRenderer>().sharedMaterials = geometry.GetComponent<MeshRenderer>().sharedMaterials;
    }

    internal static void ApplyMaterials(GameObject instance, Part part)
    {
        Directory.CreateDirectory(Folder + "/Materials");
        var materials = new Dictionary<string, Material>();
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                string name = source ? source.name : "Default";
                if (!materials.TryGetValue(name, out var material))
                {
                    string safe = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_'));
                    string path = Folder + "/Materials/" + part.id + "_" + safe + ".mat";
                    material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
                    // Reset reused assets too: an earlier assembly incorrectly made the
                    // opaque 'Glass Trim' frames transparent and left stale shader keywords.
                    var defaults = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.CopyPropertiesFromMaterial(defaults);
                    UnityEngine.Object.DestroyImmediate(defaults);
                    material.name = name;
                    material.SetColor("_BaseColor", source && source.HasProperty("_Color") ? source.color : new Color(.65f, .62f, .57f));
                    material.SetFloat("_Smoothness", .25f);
                    var spec = part.materials.FirstOrDefault(m => MatchesMaterial(m.name, name));
                    if (spec != null)
                    {
                        foreach (var map in spec.maps)
                        {
                            if (string.IsNullOrEmpty(map.path)) continue;
                            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(map.path);
                            string slot = map.slot.ToLowerInvariant();
                            if (slot.Contains("diffuse") || slot.Contains("basecolor") || slot.Contains("base_color"))
                            { material.SetTexture("_BaseMap", texture); material.SetColor("_BaseColor", Color.white); }
                            else if (slot.Contains("normal") || slot.Contains("bump"))
                            { material.SetTexture("_BumpMap", texture); material.EnableKeyword("_NORMALMAP"); }
                        }
                    }
                    MuseumDeliveryMaterials.ApplyFinish(material, spec);
                    if (name.ToLowerInvariant().Contains("glass") && !name.ToLowerInvariant().Contains("trim"))
                    {
                        material.SetColor("_BaseColor", new Color(.72f, .84f, .86f, .15f));
                        material.SetFloat("_Surface", 1); material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); material.SetFloat("_ZWrite", 0);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
                        material.SetOverrideTag("RenderType", "Transparent");
                    }
                    BaseShaderGUI.SetMaterialKeywords(material);
                    if (material.GetTexture("_MetallicGlossMap")) material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    EditorUtility.SetDirty(material);
                    materials.Add(name, material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
        }
    }

    internal static bool MatchesMaterial(string authored, string imported) =>
        authored == imported || authored.Replace(':', '_').Replace('\uFFFD', '_') == imported;

    static void Capture(GameObject instance, Bounds bounds, string path, bool top)
    {
        var ceilings = top
            ? instance.GetComponentsInChildren<Renderer>().Where(r => r.enabled &&
                (r.name.StartsWith("Teto_") || r.bounds.size.y < .06f && r.bounds.size.x > 3 &&
                    r.bounds.size.z > 3 && r.bounds.min.y > 1)).ToArray()
            : Array.Empty<Renderer>();
        foreach (var ceiling in ceilings) ceiling.enabled = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.7f, .7f, .7f);
        var light = new GameObject("InspectionSun").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);
        var camera = new GameObject("InspectionCamera").AddComponent<Camera>();
        float size = Mathf.Max(bounds.size.x, bounds.size.z);
        camera.transform.position = bounds.center + (top ? Vector3.up * size * 1.5f : new Vector3(1, 1.3f, -1) * size);
        camera.transform.LookAt(bounds.center, top ? Vector3.forward : Vector3.up);
        camera.orthographic = true; camera.orthographicSize = size * (top ? .56f : .65f);
        camera.nearClipPlane = .01f; camera.farClipPlane = size * 6 + 100;
        camera.backgroundColor = new Color(.12f, .14f, .17f); camera.clearFlags = CameraClearFlags.SolidColor;
        var rt = new RenderTexture(1600, 1400, 24);
        camera.targetTexture = rt; camera.Render();
        var old = RenderTexture.active; RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG()); RenderTexture.active = old;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(camera.gameObject); UnityEngine.Object.DestroyImmediate(light.gameObject);
        foreach (var ceiling in ceilings) ceiling.enabled = true;
    }
}
#endif
