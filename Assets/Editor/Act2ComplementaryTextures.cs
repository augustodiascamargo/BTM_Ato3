using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Act2ComplementaryTextures
{
    const string Dir = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Materials/Complementares/";
    static string Key(string s) => new string(s.Replace(':','_').Where(c => c < 128 && !char.IsControl(c)).ToArray());
    [InitializeOnLoadMethod] static void Schedule() { EditorApplication.delayCall += Pending; }
    static void Pending()
    {
        const string marker = "Documentation/Act2/ComplementaryTextures.pending";
        if (!File.Exists(marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Pending; return; }
        File.Delete(marker);
        try { Apply(); } catch (System.Exception e) { File.WriteAllText("Documentation/Act2/ComplementaryTextures.error", e.ToString()); Debug.LogException(e); }
    }
    public static void Apply()
    {
        var root = GameObject.Find("Museu_Ato2Novo1");
        if (root == null || root.scene.name != "Primeira Parte") throw new System.Exception("Abra Primeira Parte.");
        var rows = File.ReadAllLines("Documentation/Act2/ComplementaryTextureLinks.tsv").Select(l => l.Split('\t')).ToArray();
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        foreach (var row in rows.GroupBy(r => r[2]).Select(g => g.First()))
        {
            string path = row[2].Replace('\\','/');
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) throw new System.Exception("Textura não importada: " + path);
            ti.textureType = row[1] == "NormalMap" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = row[1] == "DiffuseColor" || row[1] == "Maya|baseColor";
            ti.isReadable = row[1] == "ShininessExponent" || row[1] == "ReflectionFactor";
            ti.SaveAndReimport();
        }
        var cache = new Dictionary<string, Material>();
        var report = new List<string>();
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            if (source == null) continue;
            var slots = renderer.sharedMaterials;
            for (int i=0; i<slots.Length && i<source.sharedMaterials.Length; i++)
            {
                if (source.sharedMaterials[i] == null) continue;
                string name = source.sharedMaterials[i].name;
                var links = rows.Where(r => Key(r[0]) == Key(name)).ToArray();
                if (links.Length == 0) continue;
                if (!cache.TryGetValue(name, out var mat))
                {
                    mat = slots[i] != null && slots[i].shader.name == "Universal Render Pipeline/Lit" ? new Material(slots[i]) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.name = name;
                    Texture2D rough = null, metal = null;
                    foreach (var link in links)
                    {
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(link[2].Replace('\\','/'));
                        if (tex == null) throw new System.Exception("Texture2D ausente: " + link[2]);
                        switch(link[1])
                        {
                            case "DiffuseColor": case "Maya|baseColor": mat.SetTexture("_BaseMap",tex); mat.SetColor("_BaseColor",Color.white); break;
                            case "NormalMap": mat.SetTexture("_BumpMap",tex); mat.EnableKeyword("_NORMALMAP"); break;
                            case "ShininessExponent": rough=tex; break;
                            case "ReflectionFactor": metal=tex; break;
                        }
                    }
                    if (rough != null || metal != null)
                    {
                        var packed=new Texture2D(256,256,TextureFormat.RGBA32,false,true);
                        for(int y=0;y<256;y++) for(int x=0;x<256;x++) { float u=(x+.5f)/256, v=(y+.5f)/256; float m=metal!=null?metal.GetPixelBilinear(u,v).r:0; packed.SetPixel(x,y,new Color(m,m,m,rough!=null?1-rough.GetPixelBilinear(u,v).r:.35f)); }
                        packed.Apply();
                        AssetDatabase.CreateAsset(packed,AssetDatabase.GenerateUniqueAssetPath(Dir+"MetallicSmoothness.asset"));
                        mat.SetTexture("_MetallicGlossMap",packed); mat.SetFloat("_Smoothness",1); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                    if(name.ToLowerInvariant().Contains("glass")) { mat.SetFloat("_Surface",1); mat.SetFloat("_SrcBlend",5); mat.SetFloat("_DstBlend",10); mat.SetFloat("_ZWrite",0); mat.SetColor("_BaseColor",new Color(1,1,1,.22f)); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue=3000; }
                    AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Dir+"Material.mat"));
                    cache.Add(name,mat); report.Add(name+" | "+links.Length+" mapas de textura");
                }
                slots[i]=mat;
            }
            renderer.sharedMaterials=slots; EditorUtility.SetDirty(renderer);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveScene(root.scene);
        File.WriteAllLines("Documentation/Act2/ComplementaryTexturesApplied.txt",report);
    }
}
