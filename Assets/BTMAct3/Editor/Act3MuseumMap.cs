using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mapa antigo do museu ("Segundo Ato final.fbx"). A cutscene usa hoje o museu do Ato 2 (Act3MuseumCutsceneBuilder.MapPath).
/// O FBX traz 54 imagens embutidas, mas a Unity importava os 85 materiais sem textura (o "museu cinza").
/// Aqui as texturas são extraídas e cada material vira um URP Lit ligado por remap, com a textura que o
/// próprio FBX indica (lida pelo Act3CharacterMaterialProbe). Vidros e vitrines ficam transparentes.
/// Pode rodar de novo quando o time mandar outra versão do mapa (mesmo nome de arquivo).
/// </summary>
public static class Act3MuseumMap
{
    public const string ModelPath = "Assets/BTMAct3/Modelos/Museu/SegundoAtoFinal.fbx";
    const string TextureFolder = "Assets/BTMAct3/Modelos/Museu/Texturas";
    const string MaterialFolder = "Assets/BTMAct3/Materials/Museu";

    [MenuItem("Beyond The Mirror/Ato 3/7. Importar mapa do museu (Segundo Ato)", priority = 10)]
    public static void Import()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            throw new Exception("Coloque o mapa em " + ModelPath + ".");

        importer.importLights = false;
        importer.importCameras = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.addCollider = false; // cutscene: ninguém anda com física
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        foreach (var remap in importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).ToArray())
            importer.RemoveRemap(remap);
        importer.SaveAndReimport();

        Directory.CreateDirectory(TextureFolder);
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();
        if (Directory.GetFiles(TextureFolder).All(f => f.EndsWith(".meta")))
        {
            importer.ExtractTextures(TextureFolder);
            AssetDatabase.Refresh();
        }
        // Reimporta para anotar material → textura.
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);
        Act3CharacterMaterialProbe.Found.TryGetValue(ModelPath, out var probe);
        probe ??= new Dictionary<string, Act3CharacterMaterialProbe.Info>();
        string[] textures = Directory.GetFiles(TextureFolder).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')).ToArray();

        importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        string[] names = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Material>().Select(m => m.name).Distinct().ToArray();
        int textured = 0;
        var missing = new List<string>();
        foreach (string name in names)
        {
            probe.TryGetValue(name, out var info);
            Material m = Build(name, info, textures, missing);
            if (m.GetTexture("_BaseMap") != null) textured++;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), m);
        }
        importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
        Debug.Log("ACT3_MUSEUM_MAP_OK: " + names.Length + " materiais (" + textured + " com textura) em " + MaterialFolder +
                  (missing.Count > 0 ? "\nTexturas citadas que não vieram no FBX: " + string.Join(", ", missing.Distinct()) : ""));
    }

    static Material Build(string name, Act3CharacterMaterialProbe.Info info, string[] textures, List<string> missing)
    {
        string path = MaterialFolder + "/" + Safe(name) + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (m == null)
        {
            m = new Material(lit) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = lit;

        Texture2D baseMap = Find(textures, info?.BaseTexture, false, missing);
        Texture2D normal = Find(textures, info?.NormalTexture, true, missing);
        m.SetTexture("_BaseMap", baseMap);
        m.SetTexture("_MainTex", baseMap);
        Color color = baseMap != null ? Color.white : info != null && info.HasBaseColor ? info.BaseColor : new Color(0.75f, 0.73f, 0.7f);
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BumpMap", normal);
        if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.25f);

        string key = (name + " " + (info?.BaseTexture ?? "")).ToLowerInvariant();
        bool glass = key.Contains("glass") || key.Contains("vidro") || key.Contains("vitrin") || key.Contains("lens");
        if (glass)
        {
            // Vidro: transparente e liso (as peças dentro da vitrine aparecem).
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color c = m.GetColor("_BaseColor");
            c.a = 0.22f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.9f);
        }
        else
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_ZWrite", 1f);
            m.SetOverrideTag("RenderType", "");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = -1;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Find(string[] files, string wanted, bool normal, List<string> missing)
    {
        if (string.IsNullOrEmpty(wanted))
            return null;
        string stem = Path.GetFileNameWithoutExtension(wanted.Split(':').Last());
        string file = files.FirstOrDefault(f => Path.GetFileName(f).Equals(wanted, StringComparison.OrdinalIgnoreCase))
                      ?? files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(stem, StringComparison.OrdinalIgnoreCase));
        if (file == null)
        {
            missing.Add(wanted);
            return null;
        }
        if (AssetImporter.GetAtPath(file) is TextureImporter t)
        {
            bool dirty = false;
            if (normal && t.textureType != TextureImporterType.NormalMap) { t.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (t.maxTextureSize > 2048) { t.maxTextureSize = 2048; dirty = true; }
            if (dirty) t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
    }

    static string Safe(string name) => string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
}
