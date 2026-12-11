#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class FactoryStoryArtSetup
{
    const string Folder = "Assets/Resources/FactoryStoryArt";

    [Serializable] class Manifest { public Model[] models; }
    [Serializable] class Model { public string model; public bool humanoid; public Surface[] materials; }
    [Serializable] class Surface { public string name, color; public Color tint; public bool doubleSided; public float metallic; }

    [MenuItem("Beyond The Mirror/Fábrica/Preparar personagens e espelho")]
    public static void Prepare()
    {
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "/manifest.json"));
        if (!AssetDatabase.IsValidFolder(Folder + "/Materials"))
            AssetDatabase.CreateFolder(Folder, "Materials");

        foreach (var entry in manifest.models)
        {
            string path = $"{Folder}/{entry.model}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.animationType = entry.humanoid ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (entry.humanoid) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            foreach (var slot in entry.materials)
            {
                string materialPath = $"{Folder}/Materials/{slot.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (!material)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                var texture = string.IsNullOrEmpty(slot.color) ? null :
                    AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Textures/{slot.color}");
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", texture ? Color.white : slot.tint);
                material.SetFloat("_Cull", slot.doubleSided ? (float)CullMode.Off : (float)CullMode.Back);
                material.SetFloat("_Metallic", slot.metallic);
                material.SetFloat("_Smoothness", entry.humanoid ? .22f : .52f);
                EditorUtility.SetDirty(material);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot.name), material);
            }
            importer.SaveAndReimport();
            if (entry.humanoid) ConfigureAvatar(path, importer);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model.GetComponentsInChildren<Renderer>(true).Any(renderer =>
                    renderer.sharedMaterials.Any(material => !material || !AssetDatabase.Contains(material) ||
                        material.shader.name != "Universal Render Pipeline/Lit")))
                throw new InvalidDataException("Material inválido em " + entry.model);
            Debug.Log("FACTORY_STORY_ART_READY " + entry.model);
        }
        AssetDatabase.SaveAssets();
    }

    static void ConfigureAvatar(string path, ModelImporter importer)
    {
        var transforms = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true);
        var names = transforms.Select(node => node.name).ToHashSet();
        var description = importer.humanDescription;
        description.human = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
            .Where(index => names.Contains(((HumanBodyBones)index).ToString()))
            .Select(index => new HumanBone
            {
                boneName = ((HumanBodyBones)index).ToString(),
                humanName = HumanTrait.BoneName[index],
                limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
        description.skeleton = transforms.Select(node => new SkeletonBone
        {
            name = node.name, position = node.localPosition, rotation = node.localRotation, scale = node.localScale
        }).ToArray();
        description.armStretch = description.legStretch = .05f;
        description.upperArmTwist = description.lowerArmTwist = .5f;
        description.upperLegTwist = description.lowerLegTwist = .5f;
        importer.humanDescription = description;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.SaveAndReimport();
        var avatar = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Animator>()?.avatar;
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidDataException("Avatar da fábrica inválido em " + path);
    }
}

sealed class StoryItemSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/StoryItemIcons/", StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
    }
}
#endif
