using System.IO;
using UnityEditor;
using UnityEngine;

// Importa as artes do Ethan sem substituir o player por um FBX sem skin.
public static class Act2EthanModelImport
{
    // Mantém a reimportação automática do visual quando o rig é regenerado.
    const string Root = "Assets/BTMAct2/Characters/Ethan/";
    const string Model = Root + "Models/Ethan.fbx";
    const string Pending = "Documentation/Act2/ImportEthanMaterials.pending";

    [InitializeOnLoadMethod]
    static void Schedule() => EditorApplication.delayCall += ApplyPending;

    static void ApplyPending()
    {
        if (!File.Exists(Pending)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += ApplyPending;
            return;
        }
        try { ImportMaterials(); File.Delete(Pending); }
        catch (System.Exception error) { Debug.LogException(error); }
    }

    [MenuItem("Beyond The Mirror/Ato 2/Importar materiais do Ethan")]
    public static void ImportMaterials()
    {
        var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
        if (importer == null) throw new System.InvalidOperationException("Ethan.fbx ainda não foi importado.");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.InvalidOperationException("Shader URP Lit não encontrado.");
        string[] names = { "Ethan_clothes", "Ethan_skin", "Ethan_hair", "Elisa_eye" };
        string[] textures = { "Ethan-clothes.png", "Ethan-skin.png", "Ethan-hair.png", "Victor_eyes.png" };
        for (int i = 0; i < names.Length; i++)
        {
            string texturePath = Root + "Textures/" + textures[i];
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) throw new System.InvalidOperationException("Textura ausente: " + texturePath);
            string path = Root + "Materials/" + names[i] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", i == 3 ? .65f : .25f);
            EditorUtility.SetDirty(material);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), names[i]), material);
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        string rigPath = Root + "Models/Ethan_Rigged.fbx";
        if (File.Exists(rigPath))
        {
            AssetDatabase.ImportAsset(rigPath, ImportAssetOptions.ForceSynchronousImport);
            var rigImporter = (ModelImporter)AssetImporter.GetAtPath(rigPath);
            var reference = (ModelImporter)AssetImporter.GetAtPath("Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx");
            rigImporter.animationType = ModelImporterAnimationType.Human;
            rigImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var description = reference.humanDescription;
            var rigModel = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            var transforms = rigModel.GetComponentsInChildren<Transform>(true);
            var skeleton = new SkeletonBone[transforms.Length];
            for (int i = 0; i < transforms.Length; i++)
                skeleton[i] = new SkeletonBone { name = transforms[i].name,
                    position = transforms[i].localPosition, rotation = transforms[i].localRotation,
                    scale = transforms[i].localScale };
            description.skeleton = skeleton;
            rigImporter.humanDescription = description;
            rigImporter.importAnimation = false;
            for (int i = 0; i < names.Length; i++)
                rigImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), names[i]),
                    AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + names[i] + ".mat"));
            rigImporter.SaveAndReimport();
            Avatar avatar = null;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(rigPath))
                if (asset is Avatar candidate) avatar = candidate;
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new System.InvalidOperationException("Rig exportado; o mapeamento humanoide do Ethan precisa de revisão no Inspector.");
            Directory.CreateDirectory("Assets/BTMAct2/Resources/Characters");
            AssetDatabase.Refresh();
            var visual = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(rigPath));
            visual.name = "EthanVisual";
            var animator = visual.GetComponent<Animator>();
            if (animator == null) animator = visual.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Player Animator.controller");
            animator.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(visual, "Assets/BTMAct2/Resources/Characters/EthanVisual.prefab");
            Object.DestroyImmediate(visual);
            File.WriteAllText("Documentation/Act2/EthanImportStatus.txt",
                "Rig e materiais importados. Avatar humanoide válido. Validação visual das animações pendente.");
            return;
        }
        File.WriteAllText("Documentation/Act2/EthanImportStatus.txt",
            "Modelo e quatro materiais importados. FBX sem ossos LimbNode e sem deformadores Skin/Cluster. " +
            "Player preservado até receber FBX com rig humanoide e skin weights.");
    }
}
