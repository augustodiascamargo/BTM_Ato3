#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class MuseumCharacterSetup
{
    const string Folder = "Assets/Resources/OfficialMuseum/Personagens";

    [MenuItem("Beyond The Mirror/Museu oficial/Integrar e testar personagens")]
    public static void ConfigureAndTest()
    {
        Configure();
        OfficialMuseumValidation.Run();
    }

    public static void Configure()
    {
        AssetDatabase.Refresh();
        ConfigureModel("Faxineira", 12);
        ConfigureModel("Guarda", 17);
        ConfigureModel("Guarda2", 10);
        AssetDatabase.SaveAssets();
    }

    static void ConfigureModel(string name, int meshCount)
    {
        string path = Folder + "/" + name + ".fbx";
        if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            throw new FileNotFoundException("Modelo do museu ausente.", path);

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (var identifier in importer.GetExternalObjectMap().Keys)
            importer.RemoveRemap(identifier);
        importer.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var transforms = model.GetComponentsInChildren<Transform>(true);
        var boneNames = transforms.Select(t => t.name).ToHashSet();
        var description = importer.humanDescription;
        description.human = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
            .Where(index => boneNames.Contains(((HumanBodyBones)index).ToString()))
            .Select(index => new HumanBone
            {
                boneName = ((HumanBodyBones)index).ToString(),
                humanName = HumanTrait.BoneName[index],
                limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
        description.skeleton = transforms.Select(t => new SkeletonBone
        {
            name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
        }).ToArray();
        description.armStretch = description.legStretch = .05f;
        description.upperArmTwist = description.lowerArmTwist = .5f;
        description.upperLegTwist = description.lowerLegTwist = .5f;

        foreach (var source in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                     .SelectMany(mesh => mesh.sharedMaterials).Distinct())
        {
            var material = ConfigureMaterial(name, source);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), material);
        }
        importer.animationType = ModelImporterAnimationType.Human;
        importer.humanDescription = description;
        importer.SaveAndReimport();

        model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var avatar = model.GetComponent<Animator>()?.avatar;
        var meshes = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (avatar == null || !avatar.isValid || !avatar.isHuman || description.human.Length != 21 ||
            meshes.Length != meshCount || meshes.SelectMany(mesh => mesh.sharedMaterials)
                .Any(material => material == null || material.shader.name != "Universal Render Pipeline/Lit"))
            throw new System.InvalidOperationException("Falha ao preparar o avatar de " + name + ".");
        Debug.Log("MUSEUM_NPC_READY: " + name);
    }

    static Material ConfigureMaterial(string character, Material source)
    {
        string texturePath = Folder + "/" + character + "_Texturas/" + source.name;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + ".png") ??
                      AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + ".jpg");
        Color? untexturedColor = source.name switch
        {
            "Guarda_Mangas" => new Color32(118, 96, 65, 255),
            "Guarda_Maos" => new Color32(166, 157, 143, 255),
            "Guarda_Calca" => new Color32(67, 57, 46, 255),
            "BOUCLE_CEINTURE_LOWPOLY" => new Color32(143, 113, 64, 255),
            "eye" => source.color,
            _ => null
        };
        if (texture == null && untexturedColor == null)
            throw new FileNotFoundException("Textura do museu ausente.", texturePath);

        string path = texturePath + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        Color baseColor = texture != null ? Color.white : untexturedColor.Value;
        if (character == "Guarda2" && source.name == "Ethan_clothes2")
        {
            // The original FBX uses a Lambert diffuse factor of 0.8 for the uniform.
            baseColor = new Color(.8f, .8f, .8f).gamma;
        }
        material.SetColor("_BaseColor", baseColor);
        material.SetTexture("_BaseMap", texture);
        bool eyes = source.name.StartsWith("Elisa_eye") || source.name.StartsWith("OEIL");
        bool buckle = source.name == "BOUCLE_CEINTURE_LOWPOLY";
        material.SetFloat("_Smoothness", eyes || buckle ? .42f : .18f);
        material.SetFloat("_Metallic", buckle ? .58f : 0f);
        if (source.name.Contains("hair"))
            material.SetFloat("_Cull", (float)CullMode.Off);
        EditorUtility.SetDirty(material);
        return material;
    }
}
#endif
