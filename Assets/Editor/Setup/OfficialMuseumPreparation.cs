#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OfficialMuseumPreparation
{
    [MenuItem("Beyond The Mirror/Museu oficial/Preparar prefab e três cenas")]
    public static void Prepare()
    {
        var prefab = Resources.Load<GameObject>("OfficialMuseum/MuseuJogavel");
        if (prefab != null && prefab.GetComponent<OfficialMuseumLayout>().ReformulatedModel != null)
            ReformulatedMuseumPreparation.Prepare();
        else
            PrepareLegacy();
    }

    internal static void PrepareLegacy()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        { Debug.LogWarning("Salve as cenas e saia do Play antes de preparar o museu."); return; }
        A1BathroomPreparation.Prepare();
        var previous = EditorSceneManager.GetSceneManagerSetup();
        var preview = EditorSceneManager.NewPreviewScene();
        OfficialMuseumLayout museum = null;
        try
        {
            museum = OfficialMuseumLayout.Build(false);
            SceneManager.MoveGameObjectToScene(museum.gameObject, preview);
            var serviceRooms = museum.transform.Find(A1MuseumServiceRooms.RootName);
            if (serviceRooms != null) SaveOpeningMeshes(serviceRooms);
            const string folder = "Assets/Resources/OfficialMuseum/Materials";
            Directory.CreateDirectory(folder);
            var replacements = new Dictionary<Material, Material>();
            foreach (var renderer in museum.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var source = slots[i];
                    if (source == null || AssetDatabase.Contains(source)) continue;
                    if (!replacements.TryGetValue(source, out var saved))
                    {
                        string name = string.Concat(source.name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_'));
                        string path = folder + "/" + name + ".mat";
                        saved = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (saved == null) { saved = new Material(source); AssetDatabase.CreateAsset(saved, path); }
                        else { EditorUtility.CopySerialized(source, saved); EditorUtility.SetDirty(saved); }
                        replacements.Add(source, saved);
                    }
                    slots[i] = saved;
                }
                renderer.sharedMaterials = slots;
            }
            var model = museum.transform.Find("Museu_Oficial_FBX/Part1");
            if (model != null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(MuseumDeliveryAssembly.Folder + "/Part1.fbx");
                if (!MuseumDeliveryAssembly.AuthoredHierarchyMatches(source.transform, model,
                    openSecurityDoor: museum.SecurityRoom != null ? museum.SecurityDoor : null, serviceOpenings: serviceRooms != null))
                    throw new InvalidDataException("O prefab jogável alterou uma peça original do Maya.");
            }
            if (!PrefabUtility.SaveAsPrefabAsset(museum.gameObject, "Assets/Resources/OfficialMuseum/MuseuJogavel.prefab"))
                throw new IOException("Não foi possível gravar o prefab jogável do museu.");
            AssetDatabase.SaveAssets();
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        try
        {
            Directory.CreateDirectory("Logs/OfficialMuseum/BeforeScenes");
            foreach (string name in new[] { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" })
            {
                string path = "Assets/Scenes/" + name + ".unity";
                string backup = "Logs/OfficialMuseum/BeforeScenes/" + name + ".unity";
                if (!File.Exists(backup)) File.Copy(path, backup);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var bootstrap = Object.FindAnyObjectByType<A1MuseumSceneBootstrap>();
                bootstrap.BuildPreviewInEditor();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            File.WriteAllText("Logs/OfficialMuseum/preparation.txt", "PASS: prefab, materiais URP e três cenas preparados.\n");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        AssetDatabase.SaveAssets();
    }

    static void SaveOpeningMeshes(Transform rooms)
    {
        string folder = A1BathroomPreparation.Folder;
        foreach (var collider in rooms.GetComponentsInChildren<MeshCollider>())
        {
            var mesh = collider.sharedMesh;
            if (mesh == null || AssetDatabase.Contains(mesh)) continue;
            string path = folder + "/" + mesh.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                continue;
            }
            EditorUtility.CopySerialized(mesh, saved);
            collider.GetComponent<MeshFilter>().sharedMesh = saved;
            collider.sharedMesh = saved;
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
        }
    }
}
#endif
