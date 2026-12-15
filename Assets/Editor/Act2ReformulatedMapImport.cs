using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.SceneManagement;

public static class Act2ReformulatedMapImport
{
    private const string ModelPath = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/SegundoAtoReformulado.fbx";
    private const string ScenePath = "Assets/BTMAct2/Scenes/Primeira Parte.unity";
    private const string PreviousMapName = "Museu_Ato2Novo1";
    [InitializeOnLoadMethod]
    private static void Schedule() { EditorApplication.delayCall += Pending; }
    private static void Pending()
    {
        const string marker = "Documentation/Act2/ReformulatedMap.pending";
        if (!File.Exists(marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Pending; return; }
        File.Delete(marker);
        try { Install(); } catch (System.Exception e) { File.WriteAllText("Documentation/Act2/ReformulatedMap.error", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Beyond The Mirror/Ato 2/Instalar mapa reformulado do museu")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.InvalidOperationException("Saia do Play Mode antes de instalar o mapa.");

        string previousPath = SceneManager.GetActiveScene().path;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        try
        {
            var existingMap = GameObject.Find(PreviousMapName);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) throw new System.InvalidOperationException("FBX ainda não foi importado: " + ModelPath);
            if (existingMap != null && PrefabUtility.GetCorrespondingObjectFromSource(existingMap) == model) return;
            Vector3 position = existingMap != null ? existingMap.transform.position : Vector3.zero;
            Quaternion rotation = existingMap != null ? existingMap.transform.rotation : Quaternion.identity;
            Vector3 scale = existingMap != null ? existingMap.transform.localScale : Vector3.one;
            var materials = new Dictionary<string, Material>();
            if (existingMap != null)
                foreach (var renderer in existingMap.GetComponentsInChildren<Renderer>(true))
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
                    if (source == null) continue;
                    for (int i = 0; i < renderer.sharedMaterials.Length && i < source.sharedMaterials.Length; i++)
                        if (source.sharedMaterials[i] != null && renderer.sharedMaterials[i] != null)
                            materials[source.sharedMaterials[i].name] = renderer.sharedMaterials[i];
                }
            if (existingMap != null)
            {
                if (!File.Exists("Documentation/Act2/Primeira Parte.before-ReformulatedMap.unity"))
                    File.Copy(ScenePath, "Documentation/Act2/Primeira Parte.before-ReformulatedMap.unity");
                existingMap.name = "Museu_Ato2Novo1_Anterior";
                existingMap.SetActive(false);
            }

            var map = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            map.name = PreviousMapName;
            map.transform.SetPositionAndRotation(position, rotation);
            map.transform.localScale = scale;
            foreach (var renderer in map.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null && materials.TryGetValue(slots[i].name, out var material)) slots[i] = material;
                renderer.sharedMaterials = slots;
            }

            foreach (var mesh in map.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null || mesh.sharedMesh.vertexCount < 3) continue;
                var collider = mesh.GetComponent<MeshCollider>();
                if (collider == null) collider = mesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
                collider.convex = false;
            }

            Physics.SyncTransforms();
            var surface = map.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                throw new System.InvalidOperationException("Não foi possível gerar a navegação do novo mapa.");
            AssetDatabase.CreateAsset(surface.navMeshData, AssetDatabase.GenerateUniqueAssetPath("Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/ReformulatedNavigation.asset"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            File.WriteAllText("Documentation/Act2/ReformulatedMapInstalled.txt",
                "FBX reformulado instalado. Transform preservado: " + position + " / " + scale + ". Materiais reaproveitados por nome: " + materials.Count + ". Renderers: " + map.GetComponentsInChildren<Renderer>().Length);
        }
        finally
        {
            if (opened && !string.IsNullOrEmpty(previousPath) && File.Exists(previousPath))
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
        }
    }
}
