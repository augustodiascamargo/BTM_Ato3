using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Act3PlayerModel
{
    public const string ModelName = "Elisa_Modelo";
    const string OldModelName = "HumanM_Model";
    public const string OfficialElisaPath = "Assets/Characters/Elisa/Elisa.prefab";
    const string FactoryScene = "Assets/BTMAct3/Scenes/Act3_Fabrica_Metalurgia.unity";

    public const float WorldHeight = 1.18f;

    [MenuItem("Beyond The Mirror/Ato 3/5b. Aplicar Elisa no jogador", priority = 7)]
    public static void ApplyToFactory()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(FactoryScene, OpenSceneMode.Single);
        PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (player == null)
            throw new Exception("A metalurgia não tem jogador.");
        Apply(player);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ACT3_PLAYER_MODEL_OK: Elisa aplicada no jogador da metalurgia.");
    }

    public static void Apply(PlayerController player)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(OfficialElisaPath);
        Avatar avatar = asset != null && asset.TryGetComponent(out Animator official) ? official.avatar : null;
        bool actOne = avatar != null && avatar.isValid && avatar.isHuman;
        if (!actOne)
        {
            string modelPath = Act3CharacterImporter.ModelPath("Elisa");
            asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
        }
        if (asset == null || avatar == null || !avatar.isValid)
            throw new Exception("Elisa ainda não importada: rode 'Beyond The Mirror/Ato 3/5. Importar personagens'.");

        Transform root = player.transform;
        Animator animator = player.GetComponent<Animator>();
        CharacterController capsule = player.GetComponent<CharacterController>();

        float bottom = capsule.center.y - capsule.height * 0.5f;

        Transform old = root.Find(OldModelName);
        if (old != null)
            old.gameObject.SetActive(false);

        Transform existing = root.Find(ModelName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.name = ModelName;
        model.transform.SetParent(root, false);
        model.transform.SetSiblingIndex(old != null ? old.GetSiblingIndex() : 1);
        model.transform.localRotation = Quaternion.identity;

        Animator inner = model.GetComponent<Animator>();
        Transform headBone = inner != null && inner.isHuman ? inner.GetBoneTransform(HumanBodyBones.Head) : null;
        if (actOne)
        {
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (inner != null)
                Object.DestroyImmediate(inner);
        }
        else if (inner != null)
            inner.enabled = false;
        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            r.updateWhenOffscreen = true;

        float rootScale = Mathf.Abs(root.lossyScale.y);
        float modelHeight = ModelHeight(model, headBone);
        float scale = modelHeight > 0.05f ? WorldHeight / (modelHeight * rootScale) : 1f;
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(0f, bottom, 0f);

        float height = WorldHeight / rootScale * 1.02f;
        capsule.height = height;
        capsule.center = new Vector3(0f, bottom + height * 0.5f, 0f);
        capsule.radius = Mathf.Min(capsule.radius, height * 0.24f);

        animator.avatar = avatar;
        animator.Rebind();

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(capsule);
        EditorUtility.SetDirty(model);
    }

    static float ModelHeight(GameObject model, Transform headBone)
    {
        Transform head = headBone != null ? headBone : model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith(":Head") || t.name == "Head");
        if (head == null)
            return 0f;
        float rootY = model.transform.position.y;
        float scale = Mathf.Abs(model.transform.lossyScale.y);
        return (head.position.y - rootY) / Mathf.Max(0.0001f, scale) * 1.12f;
    }
}
