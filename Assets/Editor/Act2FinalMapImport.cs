using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using System.Collections.Generic;
public static class Act2FinalMapImport
{
    public const string Model = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/SegundoAtoFinal.fbx";
    [InitializeOnLoadMethod]
    static void Schedule()
    {
        EditorApplication.delayCall += ApplyPending;
    }
    static void ApplyPending()
    {
        const string pending="Documentation/Act2/InstallFinalMap.pending";
        if(!File.Exists(pending)) return;
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorApplication.delayCall += ApplyPending; return; }
        File.Move(pending,"Documentation/Act2/InstallFinalMap.running");
        try { Inspect(); Install(); File.WriteAllText("Documentation/Act2/InstallFinalMap.done","Installed and materials applied"); }
        catch(System.Exception e) { File.WriteAllText("Documentation/Act2/InstallFinalMap.error",e.ToString()); Debug.LogException(e); }
    }
    public static void Inspect()
    {
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
        importer.isReadable = true; importer.SaveAndReimport();
        var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        var report = new StringBuilder();
        foreach (var t in instance.GetComponentsInChildren<Transform>())
        {
            var r = t.GetComponent<Renderer>();
            if (r != null) report.AppendLine(t.name + " | " + r.bounds.center.ToString("F2") + " | " + r.bounds.size.ToString("F2"));
        }
        File.WriteAllText("Documentation/Act2/FinalMuseumBounds.txt", report.ToString());
        Object.DestroyImmediate(instance);
    }

    public static void Install()
    {
        const string scenePath = "Assets/BTMAct2/Scenes/Primeira Parte.unity";
        const string backup = "Documentation/Act2/Primeira Parte.before-SegundoAtoFinal.unity";
        if (!File.Exists(backup)) File.Copy(scenePath, backup);
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        if(!scene.isLoaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        EditorSceneManager.SaveScene(scene, "Documentation/Act2/Primeira Parte.session-before-Final.unity", true);
        var old = GameObject.Find("Museu_Ato2Novo1");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (model == null) throw new System.Exception("Modelo não importado.");
        if(old != null) { old.SetActive(false); old.name = "Museu_Anterior_Ato2Novo1_Desativado"; }
        var map = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        map.name = "Museu_Ato2Novo1";
        map.transform.localScale = Vector3.one;
        map.transform.position = new Vector3(0, 0.52f, 0);
        var materials = new Dictionary<Material, Material>();
        const string materialDir = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Materials/MuseuFinal";
        Directory.CreateDirectory(materialDir); AssetDatabase.Refresh();
        int index = 0;
        foreach (var renderer in map.GetComponentsInChildren<Renderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int j=0;j<slots.Length;j++)
            {
                var original = slots[j]; if (original == null) continue;
                if (!materials.TryGetValue(original, out var converted))
                {
                    converted = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    converted.name = original.name;
                    converted.color = original.HasProperty("_Color") ? original.color : Color.gray;
                    if (original.mainTexture != null) converted.mainTexture = original.mainTexture;
                    converted.SetFloat("_Cull", 0f);
                    AssetDatabase.CreateAsset(converted, materialDir + "/Material_" + index++ + ".mat");
                    materials.Add(original, converted);
                }
                slots[j] = converted;
            }
            renderer.sharedMaterials = slots;
        }
        foreach (var mesh in map.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.sharedMesh == null || mesh.sharedMesh.vertexCount < 3) continue;
            var collider = mesh.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh.sharedMesh; collider.convex = false;
        }
        Physics.SyncTransforms();
        var nav = map.AddComponent<NavMeshSurface>();
        nav.collectObjects = CollectObjects.Children;
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        nav.BuildNavMesh();
        if (nav.navMeshData == null) throw new System.Exception("Não foi possível gerar navegação.");
        AssetDatabase.CreateAsset(nav.navMeshData, materialDir + "/MuseuNavigation.asset");
        var player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null) throw new System.Exception("Jogador ausente.");
        Vector3 spawn = new Vector3(-8, 0.1f, -8);
        if (!NavMesh.SamplePosition(spawn, out var hit, 3f, NavMesh.AllAreas)) throw new System.Exception("Entrada sem piso navegável.");
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        float bottom = (controller.center.y - controller.height * 0.5f) * player.transform.lossyScale.y;
        player.transform.position = hit.position + Vector3.up * (0.08f - bottom);
        player.transform.rotation = Quaternion.identity;
        controller.enabled = true;
        var camera = Object.FindAnyObjectByType<CameraController>();
        if (camera != null) camera.transform.position = player.transform.position + new Vector3(0, 1.2f, -2.2f);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Act2FinalMapMaterials.Run();
        File.WriteAllText("Documentation/Act2/FinalMuseumInstalled.txt", "Map installed. Original scale 1. Non-convex mesh collisions. Spawn: " + hit.position + "\nMission placement awaits room identification.\n");
    }

}
