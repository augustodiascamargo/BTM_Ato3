using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Materiais URP do Metalurgia.fbx.
/// O FBX traz as texturas embutidas e materiais do Maya (standardSurface/openPBR) que o URP importa
/// sem textura. Aqui as texturas são extraídas e cada material do modelo é trocado (remap do importador)
/// por um URP Lit com cor base, normal e emissão — fica valendo para qualquer cena que use o modelo.
/// </summary>
public static class Act3MapMaterials
{
    const string Model = Act3MapLayout.MapModel;
    const string TextureFolder = "Assets/BTMAct3/Modelos/Metalurgia/Texturas";
    const string MaterialFolder = "Assets/BTMAct3/Materials/Mapa";

    sealed class Spec
    {
        public string Base, Normal, Emission;
        public Color Tint = Color.white;
        public float Smoothness = 0.25f, Metallic = 0f;
        public Vector2 Tiling = Vector2.one;
    }

    // Material do Maya → texturas (lidas das conexões do próprio FBX).
    static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
    {
        ["forno_forja"] = new Spec { Base = "Blacksmith Asset Pack_Forge_BaseColor.png", Normal = "Blacksmith Asset Pack_Forge_Normal.png", Emission = "Blacksmith Asset Pack_Forge_Emissive.png", Metallic = 0.3f },
        ["bellow_forja"] = new Spec { Base = "Blacksmith Asset Pack_Bellows_BaseColor.png", Normal = "Blacksmith Asset Pack_Bellows_Normal.png" },
        ["barril"] = new Spec { Base = "Barrels_DefaultMaterial_BaseColor.1001.png" },
        ["coluna_de_madeira"] = new Spec { Base = "Support_Beam_2K_Albedo.png", Normal = "Support_Beam_2K_Normal.png" },
        ["vigas_de_metal"] = new Spec { Base = "beam_01_a_01_d.png", Normal = "beam_01_a_01_n.png", Metallic = 0.6f, Smoothness = 0.35f },
        ["standardSurface11"] = new Spec { Base = "do_shakh_DefaultMaterial_BaseColor.png", Normal = "do_shakh_DefaultMaterial_Normal.png" },
        ["Quench_ou_coisinha"] = new Spec { Base = "Blacksmith Asset Pack_Quench Trough_BaseColor.png", Normal = "Blacksmith Asset Pack_Quench Trough_Normal.png" },
        ["barril_de_madeira"] = new Spec { Base = "barrel_d.png", Normal = "barrel_n.png" },
        ["caixote_pequenos"] = new Spec { Base = "DefaultMaterial_d.png", Normal = "DefaultMaterial_n.png" },
        ["Bigorna"] = new Spec { Base = "Enclume_low_blinn1_BaseColor.tga.png", Normal = "Enclume_low_blinn1_Normal.tga.png", Metallic = 0.7f, Smoothness = 0.4f },
        ["standardSurface22"] = new Spec { Base = "painted_concrete_02_diff_4k.jpg", Normal = "painted_concrete_02_nor_gl_4k.jpg", Tiling = new Vector2(6f, 6f) },
        ["armazenamentos"] = new Spec { Base = "UV azul tecido.PNG", Normal = "ind_cargotarp_01_mt_Normal_OpenGL.jpeg" },
        ["caixote_grande"] = new Spec { Base = "DefaultMaterial_Base_color.png", Normal = "DefaultMaterial_Normal_OpenGL.png" },
        ["carrinho"] = new Spec { Base = "WoodWheelbarrow_DryWood_BaseColor.jpg", Normal = "WoodWheelbarrow_DryWood_Normal.jpg" },
        ["caixote_médio"] = new Spec { Base = "CrateClosed.001_BaseColor.1001.png", Normal = "CrateClosed.001_Normal.1001.png" },
        ["mesa_de_ferramentas"] = new Spec { Base = "Blacksmith Asset Pack_Workbench_BaseColor.png", Normal = "Blacksmith Asset Pack_Workbench_Normal.png" },
        ["Parede_1_teste"] = new Spec { Base = "UV azul.PNG" },
        // Sem textura no FBX: tons da paleta do passado (cinza azulado).
        ["openPBR_shader1"] = new Spec { Base = "painted_concrete_02_diff_4k.jpg", Normal = "painted_concrete_02_nor_gl_4k.jpg", Tint = new Color(0.42f, 0.46f, 0.55f), Tiling = new Vector2(3f, 1f) },
        ["Default_Material"] = new Spec { Base = "painted_concrete_02_diff_4k.jpg", Normal = "painted_concrete_02_nor_gl_4k.jpg", Tint = new Color(0.42f, 0.46f, 0.55f) },
        ["pasted__rampShader5"] = new Spec { Base = "painted_concrete_02_diff_4k.jpg", Normal = "painted_concrete_02_nor_gl_4k.jpg", Tint = new Color(0.5f, 0.52f, 0.56f), Tiling = new Vector2(8f, 8f) },
        ["rampShader12"] = new Spec { Tint = new Color(0.16f, 0.15f, 0.15f) },
        // Versão de 30/11 do mapa: porta de metal no canto noroeste e materiais renomeados no Maya.
        ["porta_de_metal"] = new Spec { Base = "Porta_Metal_BaseColor.png", Normal = "Porta_Metal_Normal.png", Metallic = 0.6f, Smoothness = 0.35f },
        ["openPBR_shader2"] = new Spec { Base = "painted_concrete_02_diff_4k.jpg", Normal = "painted_concrete_02_nor_gl_4k.jpg", Tint = new Color(0.42f, 0.46f, 0.55f), Tiling = new Vector2(3f, 1f) },
        ["standardSurface25"] = new Spec { Tint = new Color(0.16f, 0.15f, 0.15f) },
    };

    [MenuItem("Beyond The Mirror/Ato 3/Aplicar materiais do mapa", priority = 5)]
    public static void Apply()
    {
        if (!(AssetImporter.GetAtPath(Model) is ModelImporter importer))
            return;

        if (!Directory.Exists(TextureFolder) || Directory.GetFiles(TextureFolder).Length == 0)
        {
            Directory.CreateDirectory(TextureFolder);
            importer.ExtractTextures(TextureFolder);
            AssetDatabase.Refresh();
        }
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();

        // Nomes reais dos materiais dentro do modelo (podem vir com acentos trocados).
        string[] embedded = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Material>().Select(m => m.name)
            .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name))
            .Distinct().ToArray();

        int applied = 0;
        foreach (var pair in Specs)
        {
            string name = embedded.FirstOrDefault(e => Key(e) == Key(pair.Key)) ?? pair.Key;
            Material material = Build(pair.Key, pair.Value);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
            applied++;
        }
        importer.SaveAndReimport();
        Debug.Log("ACT3_MAP_MATERIALS: " + applied + " materiais URP ligados ao Metalurgia.fbx (texturas em " + TextureFolder + ").");
    }

    static string Key(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]", "");

    static Material Build(string name, Spec spec)
    {
        string path = MaterialFolder + "/" + Safe(name) + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", spec.Tint);
        material.SetFloat("_Smoothness", spec.Smoothness);
        material.SetFloat("_Metallic", spec.Metallic);

        Texture2D baseMap = Tex(spec.Base, false, true);
        material.SetTexture("_BaseMap", baseMap);
        material.SetTextureScale("_BaseMap", spec.Tiling);

        Texture2D normal = Tex(spec.Normal, true, false);
        material.SetTexture("_BumpMap", normal);
        if (normal != null) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");

        Texture2D emission = Tex(spec.Emission, false, true);
        if (emission != null)
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", new Color(2.2f, 1.1f, 0.45f));
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Tex(string file, bool normal, bool srgb)
    {
        if (string.IsNullOrEmpty(file)) return null;
        string path = TextureFolder + "/" + file;
        if (AssetImporter.GetAtPath(path) is TextureImporter t)
        {
            bool dirty = false;
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (t.textureType != type) { t.textureType = type; dirty = true; }
            if (t.sRGBTexture != srgb && !normal) { t.sRGBTexture = srgb; dirty = true; }
            if (t.maxTextureSize > 2048) { t.maxTextureSize = 2048; dirty = true; }
            if (dirty) t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static string Safe(string name) => string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
}
