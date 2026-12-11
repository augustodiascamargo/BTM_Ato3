#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class EthanCharacterSetup
{
    public const string Folder = "Assets/Characters/Ethan";
    public const string ModelPath = Folder + "/Ethan-Rig.fbx";
    public const string PrefabPath = Folder + "/EthanVisual.prefab";
    public static readonly string[] MuseumScenes = { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" };

    [MenuItem("Beyond The Mirror/Ethan/Integrar e testar no museu")]
    public static void ConfigureAndTest()
    {
        Configure();
        EthanMuseumValidation.Run();
    }

    [MenuItem("Beyond The Mirror/Ethan/Integrar nas cenas do museu")]
    public static void Configure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve as cenas e saia do Play antes de integrar o Ethan.");

        AssetDatabase.Refresh();
        var model = ImportHumanoid();
        var avatar = model.GetComponent<Animator>().avatar;
        SaveVisualPrefab(model);
        var visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string sceneName in MuseumScenes)
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
                var player = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<A1PlayerController>(true)).Single();
                Install(player, visualPrefab, avatar);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Falha ao salvar " + sceneName);
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        AssetDatabase.SaveAssets();
        Debug.Log("ETHAN_SETUP_PASS: Avatar Humanoid e três cenas do museu atualizados.");
    }

    static GameObject ImportHumanoid()
    {
        if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            throw new FileNotFoundException("FBX do Ethan ausente.", ModelPath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.optimizeBones = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var bones = model.GetComponentsInChildren<Transform>(true);
        var namedBones = new HashSet<string>(bones.Select(t => t.name));
        var human = Enumerable.Range(0, (int)HumanBodyBones.LastBone)
            .Where(i => namedBones.Contains(((HumanBodyBones)i).ToString()))
            .Select(i => new HumanBone
            {
                boneName = ((HumanBodyBones)i).ToString(), humanName = HumanTrait.BoneName[i],
                limit = new HumanLimit { useDefaultValues = true }
            }).ToArray();
        var description = importer.humanDescription;
        description.human = human;
        description.skeleton = bones.Select(t => new SkeletonBone
        {
            name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
        }).ToArray();
        description.armStretch = description.legStretch = .05f;
        description.upperArmTwist = description.lowerArmTwist = .5f;
        description.upperLegTwist = description.lowerLegTwist = .5f;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.humanDescription = description;
        importer.SaveAndReimport();
        model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var avatar = model.GetComponent<Animator>()?.avatar;
        if (avatar == null || !avatar.isValid || !avatar.isHuman || human.Length != 21)
            throw new InvalidOperationException("O esqueleto do Ethan não gerou um avatar Humanoid válido.");
        return model;
    }

    static void SaveVisualPrefab(GameObject model)
    {
        const string materialFolder = Folder + "/Materials";
        Directory.CreateDirectory(materialFolder);
        var materialNames = new Dictionary<string, Material>();
        var instance = Object.Instantiate(model);
        try
        {
            instance.name = "EthanVisual";
            Object.DestroyImmediate(instance.GetComponent<Animator>());
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string name = slots[i].name;
                    if (!materialNames.TryGetValue(name, out var material))
                    {
                        material = CreateMaterial(materialFolder, name);
                        materialNames.Add(name, material);
                    }
                    slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }
            if (materialNames.Count != 4 || !PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath))
                throw new IOException("Falha ao gravar o prefab visual do Ethan com seus quatro materiais.");
        }
        finally { Object.DestroyImmediate(instance); }
    }

    static Material CreateMaterial(string folder, string name)
    {
        string texture = name switch
        {
            "Ethan_clothes" => "Ethan-clothes.png",
            "Ethan_eyes" => "Ethan-eyes.png",
            "Ethan_hair" => "Ethan-hair.png",
            "Ethan_skin" => "Ethan-skin.png",
            _ => throw new InvalidDataException("Material do Ethan desconhecido: " + name)
        };
        var image = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + texture);
        if (image == null) throw new FileNotFoundException("Textura do Ethan ausente.", texture);
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", image);
        material.SetFloat("_Smoothness", name == "Ethan_eyes" ? .42f : .18f);
        if (name == "Ethan_hair")
        {
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", .35f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Install(A1PlayerController player, GameObject visualPrefab, Avatar avatar)
    {
        var animator = player.GetComponent<Animator>();
        var character = player.GetComponent<EthanCharacterVisual>();
        Transform oldVisual;
        Avatar oldAvatar;
        if (character == null)
        {
            oldVisual = player.transform.Cast<Transform>().Single(child => child.GetComponentInChildren<SkinnedMeshRenderer>(true) != null);
            oldAvatar = animator.avatar;
            character = player.gameObject.AddComponent<EthanCharacterVisual>();
        }
        else
        {
            oldVisual = character.MuseumNpcTemplate;
            oldAvatar = character.MuseumNpcAvatar;
            if (character.Model != null) Object.DestroyImmediate(character.Model.gameObject);
        }
        oldVisual.gameObject.SetActive(false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, player.transform);
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        model.transform.localScale = Vector3.one;
        character.Configure(model.transform, oldVisual, oldAvatar);
        character.AlignToCapsule(player.GetComponent<CharacterController>());
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(character);
    }
}
#endif
