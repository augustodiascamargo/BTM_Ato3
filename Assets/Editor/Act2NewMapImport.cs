using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using System.Collections.Generic;
public static class Act2NewMapImport
{
    public const string Model = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/Ato2Novo1.fbx";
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
        File.WriteAllText("Documentation/Act2/NewMuseumBounds.txt", report.ToString());
        Object.DestroyImmediate(instance);
    }

    public static void Install()
    {
        const string scenePath = "Assets/BTMAct2/Scenes/Primeira Parte.unity";
        const string backup = "Documentation/Act2/Primeira Parte.before-Ato2Novo1.unity";
        if (!File.Exists(backup)) File.Copy(scenePath, backup);
        var scene = EditorSceneManager.OpenScene(scenePath);
        if (GameObject.Find("Museu_Ato2Novo1") != null) throw new System.Exception("O mapa novo já está instalado.");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (model == null) throw new System.Exception("Modelo não importado.");
        var map = (GameObject)PrefabUtility.InstantiatePrefab(model);
        map.name = "Museu_Ato2Novo1";
        map.transform.localScale = Vector3.one * 5f;
        map.transform.position = new Vector3(0, 0.4f, 0);
        var materials = new Dictionary<Material, Material>();
        const string materialDir = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Materials/NovoMuseu";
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
        Vector3 spawn = new Vector3(-2, 0.1f, -18);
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
        File.WriteAllText("Documentation/Act2/NewMuseumInstalled.txt", "Map installed. Uniform scale 5. Non-convex mesh collisions. Spawn: " + hit.position + "\nMission placement awaits room identification.\n");
    }

    public static void Plan()
    {
        EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Primeira Parte.unity");
        var map = GameObject.Find("Museu_Ato2Novo1");
        var texture = new Texture2D(1000,1000,TextureFormat.RGB24,false);
        var pixels = new Color32[1000000];
        for(int i=0;i<pixels.Length;i++) pixels[i]=new Color32(245,245,245,255);
        var report = new StringBuilder();
        foreach(var mf in map.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=mf.sharedMesh; if(mesh==null) continue;
            var r=mf.GetComponent<Renderer>();
            report.AppendLine(mf.name+" | "+mf.gameObject.activeInHierarchy+" | "+r.bounds);
            var v=mesh.vertices; var tr=mesh.triangles;
            for(int i=0;i<v.Length;i++) v[i]=mf.transform.TransformPoint(v[i]);
            for(int i=0;i<tr.Length;i+=3)
            {
                Vector3 a=v[tr[i]],b=v[tr[i+1]],c=v[tr[i+2]];
                var crossings=new List<Vector3>(3);
                Cross(a,b,crossings);Cross(b,c,crossings);Cross(c,a,crossings);
                if(crossings.Count<2)continue;
                Vector3 start=crossings[0],end=crossings[1];
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(start,end)*20));
                for(int j=0;j<=steps;j++)
                {
                    var pt=Vector3.Lerp(start,end,j/(float)steps);
                    int x=Mathf.RoundToInt((pt.x+25)*14),y=Mathf.RoundToInt((pt.z+30)*14);
                    if(x>=0&&x<1000&&y>=0&&y<1000)pixels[y*1000+x]=new Color32(20,20,20,255);
                }
            }
        }
        texture.SetPixels32(pixels);texture.Apply();
        File.WriteAllBytes("Documentation/Act2/MuseumSlice.png",texture.EncodeToPNG());
        File.WriteAllText("Documentation/Act2/AllMuseumMeshes.txt",report.ToString());
    }
    static void Cross(Vector3 a, Vector3 b, List<Vector3> hits)
    {
        if((a.y<1.2f)==(b.y<1.2f))return;
        hits.Add(Vector3.Lerp(a,b,(1.2f-a.y)/(b.y-a.y)));
    }
}

