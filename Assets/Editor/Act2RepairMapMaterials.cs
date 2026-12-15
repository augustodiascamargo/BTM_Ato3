using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class Act2RepairMapMaterials
{
    const string Tex = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Textures/Ato2Novo1/";
    [InitializeOnLoadMethod]
    static void ApplyPending()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists("Documentation/Act2/ApplyMaterials.pending")) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += ApplyPending; return; }
            try { Run(); File.Delete("Documentation/Act2/ApplyMaterials.pending"); }
            catch (System.Exception error) { File.WriteAllText("Documentation/Act2/MaterialRepairError.txt", error.ToString()); Debug.LogException(error); }
        };
    }
    public static void Run()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var links = File.ReadAllLines("Documentation/Act2/MaterialTextureLinks.tsv").Select(l=>l.Split('\t')).ToArray();
        foreach(var line in links)
        {
            var importer=AssetImporter.GetAtPath(Tex+line[2]) as TextureImporter;
            if(importer==null)continue;
            bool normal=line[1]=="NormalMap";
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=line[1]=="DiffuseColor";
            importer.isReadable=true;
            if(normal && line[2].Contains("DirectX")) importer.flipGreenChannel=true;
            importer.SaveAndReimport();
        }
        var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/BTMAct2/Scenes/Primeira Parte.unity");
        bool openedForRepair=!scene.isLoaded;
        if(openedForRepair) scene=EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Primeira Parte.unity",OpenSceneMode.Additive);
        var root=scene.GetRootGameObjects().First(g=>g.name=="Museu_Ato2Novo1");
        var report=new List<string>();
        var originalNames=new Dictionary<Material,string>();
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var source=PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            if(source==null)continue;
            for(int slot=0;slot<renderer.sharedMaterials.Length && slot<source.sharedMaterials.Length;slot++)
                if(renderer.sharedMaterials[slot]!=null && source.sharedMaterials[slot]!=null)
                    originalNames[renderer.sharedMaterials[slot]]=source.sharedMaterials[slot].name;
        }
        foreach(var mat in root.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct())
        {
            string originalName=originalNames.TryGetValue(mat,out var name)?name:mat.name;
            var own=links.Where(l=>l[0]==originalName).ToArray();
            report.Add("MATERIAL: "+mat.name+" = "+originalName+" / ligações "+own.Length);
            foreach(var line in own)
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+line[2]);
                if(texture==null){report.Add("AUSENTE: "+mat.name+" / "+line[2]);continue;}
                if(line[1]=="DiffuseColor") {mat.SetTexture("_BaseMap",texture);mat.SetColor("_BaseColor",Color.white);report.Add("COR: "+mat.name+" -> "+line[2]);}
                if(line[1]=="NormalMap"){mat.SetTexture("_BumpMap",texture);mat.EnableKeyword("_NORMALMAP");}
            }
            var roughLine=own.FirstOrDefault(l=>l[1]=="ShininessExponent");
            var metalLine=own.FirstOrDefault(l=>l[1]=="ReflectionFactor");
            var rough=roughLine==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+roughLine[2]);
            var metal=metalLine==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Tex+metalLine[2]);
            if(rough!=null || metal!=null)
            {
                int size=512;var packed=new Texture2D(size,size,TextureFormat.RGBA32,false,true);var pixels=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {float u=(x+.5f)/size,v=(y+.5f)/size;float m=metal!=null?metal.GetPixelBilinear(u,v).r:0f;float smooth=rough!=null?1f-rough.GetPixelBilinear(u,v).r:.35f;pixels[y*size+x]=new Color(m,m,m,smooth);}
                packed.SetPixels(pixels);packed.Apply();
                string path=Tex+"Packed_"+Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(mat))+".png";
                File.WriteAllBytes(path,packed.EncodeToPNG());Object.DestroyImmediate(packed);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.sRGBTexture=false;ti.SaveAndReimport();
                mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));mat.SetFloat("_Smoothness",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            mat.SetColor("_EmissionColor",Color.black);mat.DisableKeyword("_EMISSION");
            if(originalName.ToLowerInvariant().Contains("glass"))
            {
                mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);mat.SetFloat("_ZWrite",0);
                var color=mat.GetColor("_BaseColor");color.a=.22f;mat.SetColor("_BaseColor",color);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;
            }
            EditorUtility.SetDirty(mat);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllLines("Documentation/Act2/MaterialRepairReport.txt",report);
        if(openedForRepair) EditorSceneManager.CloseScene(scene,true);
    }
}
