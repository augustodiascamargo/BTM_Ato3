#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ElisaCharacterSetup
{
    public const string Folder = "Assets/Characters/Elisa";
    public const string ModelPath = Folder + "/Elisa_Rigged.fbx";
    public const string PrefabPath = Folder + "/Elisa.prefab";

    [MenuItem("Beyond The Mirror/Elisa/Importar e integrar personagem")]
    public static void Configure()
    {
        Directory.CreateDirectory("Logs/ElisaReview");
        AssetDatabase.Refresh();
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        // Read the actual bind pose before building the humanoid avatar. Maya
        // and Blender exports can use different root transforms and units.
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.isReadable = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.optimizeGameObjects = false;
        // The covered legs still need their joints for humanoid retargeting,
        // even when they do not influence visible vertices beneath the skirt.
        importer.optimizeBones = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
        var bindModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var skeleton = bindModel.GetComponentsInChildren<Transform>(true)
            .Select(t => new SkeletonBone
            {
                name = t.name,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale
            }).ToArray();
        importer.animationType = ModelImporterAnimationType.Human;
        // Explicit map shared by the fitted rig and the adjusted Maya model.
        var names = new[]
        {
            "Hips",
            "Spine",
            "Chest",
            "Neck",
            "Head",
            "LeftShoulder",
            "RightShoulder",
            "LeftUpperArm",
            "RightUpperArm",
            "LeftLowerArm",
            "RightLowerArm",
            "LeftHand",
            "RightHand",
            "LeftUpperLeg",
            "RightUpperLeg",
            "LeftLowerLeg",
            "RightLowerLeg",
            "LeftFoot",
            "RightFoot",
            "LeftToes",
            "RightToes"
        };
        var desc = importer.humanDescription;
        desc.skeleton = skeleton;
        desc.human = names.Select(n => new HumanBone { boneName = n, humanName = HumanTrait.BoneName[(int)Enum.Parse(typeof(HumanBodyBones), n)], limit = new HumanLimit { useDefaultValues = true } }).ToArray();
        desc.armStretch = .05f;
        desc.legStretch = .05f;
        desc.upperArmTwist = .5f;
        desc.lowerArmTwist = .5f;
        desc.upperLegTwist = .5f;
        desc.lowerLegTwist = .5f;
        desc.feetSpacing = 0;
        importer.humanDescription = desc;
        importer.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var avatar = model.GetComponent<Animator>().avatar;
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new Exception("Elisa humanoid avatar is invalid");
        var instance = UnityEngine.Object.Instantiate(model);
        instance.name = "Elisa";
        var animator = instance.GetComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/CombatFemale.overrideController");
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        instance.AddComponent<ElisaGarmentMotion>();
        instance.AddComponent<ElisaCombatStance>();
        Directory.CreateDirectory(Folder + "/Materials");
        foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            renderer.updateWhenOffscreen = true;
            // FBX import can initialize corrective shapes at their full weight.
            // Save the neutral garment; ElisaGarmentMotion drives poses in Play.
            for (int i = 0; i < renderer.sharedMesh.blendShapeCount; i++)
                renderer.SetBlendShapeWeight(i, 0);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(MaterialFor).ToArray();
        }

        PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        // Physical Elisa scenes only; the museum deliberately retains Ethan's body.
        foreach (string path in new[]
        {
            "Assets/Scenes/A1_Fabrica_Turno.unity",
            "Assets/BTM.unity",
            "Assets/Scenes/SampleScene.unity"
        }

        )
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<A1PlayerController>(true)).SingleOrDefault();
            if (player == null)
                continue;
            Install(player);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/A1_Fabrica_Turno.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("ELISA_SETUP_PASS: humanoid avatar, textures, prefab and factory/player scenes configured");
    }

    static Material MaterialFor(Material source)
    {
        string name = source.name;
        string path = Folder + "/Materials/" + name.Replace(':', '_') + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }

        string texture = name switch
        {
            "Elisa_skin" => "Elisa-skin.jpeg",
            "Elisa_crease" => "Elisa-skin.jpeg",
            "Elisa_coveredLegs" => "Elisa-skin.jpeg",
            "Elisa_apron" => "Elisa-apron.png",
            "Elisa_cloth" => "Elisa-cloth.jpeg",
            "Elisa_Hair" => "Elisa-hair.png",
            "Elisa_franja" => "Elisa-franja.png",
            "Elisa_boots" => "Elisa-boots.png",
            "Elisa_eye" => "Victor_eyes.png",
            _ => null
        };
        mat.SetColor(
            "_BaseColor",
            texture != null ? Color.white : name == "Elisa_crease" ? new Color(.32f, .16f, .12f) : new Color(.045f, .025f, .018f));
        mat.SetTexture("_BaseMap", texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + texture));
        mat.SetFloat("_Smoothness", name == "Elisa_eye" ? .55f
            : name == "Elisa_cloth" || name == "Elisa_apron" ? .10f : .18f);
        mat.SetFloat("_Cull", 0); // Dress and hair cards must remain visible from inside.
        if (name == "Elisa_Hair" || name == "Elisa_franja")
        {
            mat.SetFloat("_AlphaClip", 1);
            mat.SetFloat("_Cutoff", .35f);
            mat.EnableKeyword("_ALPHATEST_ON");
        }

        if (name == "Elisa_coveredLegs")
        {
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetShaderPassEnabled("ShadowCaster", false);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Install(A1PlayerController player)
    {
        var root = player.transform;
        var existing = root.Find("ElisaVisual");
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            renderer.enabled = false;
        var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        var sourceAnimator = model.GetComponent<Animator>();
        var animator = player.GetComponent<Animator>();
        animator.avatar = sourceAnimator.avatar;
        animator.runtimeAnimatorController = sourceAnimator.runtimeAnimatorController;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        UnityEngine.Object.DestroyImmediate(sourceAnimator);
        // Keep the exact imported skeleton paths beneath the original gameplay root.
        model.name = "ElisaVisual";
        model.transform.SetParent(root, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        player.SetCharacterRole(A1PlayerCharacterRole.Elisa);
        var capsule = player.GetComponent<CharacterController>();
        capsule.height = 1.78f;
        capsule.center = Vector3.up * .89f;
        capsule.radius = .25f;
        capsule.skinWidth = .03f;
        capsule.stepOffset = .25f;
        player.standingHeight = 1.78f;
        player.crouchingHeight = 1.05f;
        EditorUtility.SetDirty(capsule);
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(animator);
    }
}
#endif
