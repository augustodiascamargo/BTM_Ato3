using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Act2ReformulatedTextures
{
    const string Base = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/";
    [InitializeOnLoadMethod] static void Schedule() { EditorApplication.delayCall += Pending; }
    static void Pending()
    {
        const string marker = "Documentation/Act2/ReformulatedTextures.pending";
        if (!File.Exists(marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Pending; return; }
        File.Delete(marker);
        try { Apply(); } catch (System.Exception e) { Debug.LogException(e); File.WriteAllText("Documentation/Act2/ReformulatedTextures.error", e.ToString()); }
    }
    [MenuItem("Beyond The Mirror/Ato 2/Aplicar texturas reformuladas")]
    public static void Apply()
    {
        var root = GameObject.Find("Museu_Ato2Novo1");
        if (root == null || root.scene.path != "Assets/BTMAct2/Scenes/Primeira Parte.unity") throw new System.Exception("Abra a Primeira Parte.");
        Directory.CreateDirectory(Base + "Materials/Reformulado");
        AssetDatabase.Refresh();
        foreach (string required in new[] { "Parede.jpg", "Chao.png", "camera.png", "totem.jpeg", "vitrine.png" })
        {
            string path = Base + "Textures/Reformulado/" + required;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                throw new System.Exception("Não foi possível importar a textura: " + path);
        }
        var cache = new Dictionary<string, Material>();
        var report = new List<string>();
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            if (source == null) continue;
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length && i < source.sharedMaterials.Length; i++)
            {
                if (source.sharedMaterials[i] == null) continue;
                string name = source.sharedMaterials[i].name;
                string n = name.ToLowerInvariant();
                string file = null;
                if (n.Contains("parede") || n == "standardsurface5" || n == "standardsurface6") file = "Parede.jpg";
                else if (n.Contains("chao") || n.Contains("chão")) file = "Chao.png";
                else if (n.EndsWith("camera")) file = "camera.png";
                else if (n.EndsWith("totem")) file = "totem.jpeg";
                else if (n.Contains("vitrini")) file = "vitrine.png";
                if (file == null) continue;
                if (!cache.TryGetValue(name, out var mat))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "Textures/Reformulado/" + file);
                    if (tex == null) throw new System.Exception("Textura ausente: " + file);
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.name = name;
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Smoothness", 0.25f);
                    mat.SetFloat("_Cull", 0f);
                    AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(Base + "Materials/Reformulado/Material.mat"));
                    cache.Add(name, mat);
                    report.Add(name + " => " + file);
                }
                slots[i] = mat;
            }
            renderer.sharedMaterials = slots;
            EditorUtility.SetDirty(renderer);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        File.WriteAllLines("Documentation/Act2/ReformulatedTexturesApplied.txt", report);
    }
}
