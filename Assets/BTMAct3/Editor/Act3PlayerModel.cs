using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Troca o visual do jogador da metalurgia (boneco HumanM_Model do Act2_PlayerRig) pelo modelo real da Elisa.
/// Só mexe na instância do Ato 3 (overrides na cena); o prefab Act2_PlayerRig do time não muda.
/// Mantém o Act3_Jogador.controller, PlayerController, PlayerPickup, Act3Combat etc. — o Animator do Player
/// passa a usar o Avatar da Elisa, e os scripts acham os ossos pelos HumanBodyBones.
/// Chamado pelo Act3Builder ao recriar a fábrica e pelo menu "5b. Aplicar Elisa no jogador".
/// </summary>
public static class Act3PlayerModel
{
    public const string ModelName = "Elisa_Modelo";
    const string OldModelName = "HumanM_Model";
    const string FactoryScene = "Assets/BTMAct3/Scenes/Act3_Fabrica_Metalurgia.unity";

    /// <summary>Altura da Elisa no mundo: o mapa foi ampliado para o teto ficar a ~3,2× essa altura.</summary>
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

    /// <summary>Põe o modelo da Elisa no jogador (pode ser chamado de novo: refaz do zero).</summary>
    public static void Apply(PlayerController player)
    {
        string modelPath = Act3CharacterImporter.ModelPath("Elisa");
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
        if (asset == null || avatar == null || !avatar.isValid)
            throw new Exception("Elisa ainda não importada: rode 'Beyond The Mirror/Ato 3/5. Importar personagens'.");

        Transform root = player.transform;
        Animator animator = player.GetComponent<Animator>();
        CharacterController capsule = player.GetComponent<CharacterController>();

        // Base da cápsula no espaço local do Player (onde ficam os pés). Mantida, para o jogador
        // continuar no mesmo lugar do chão.
        float bottom = capsule.center.y - capsule.height * 0.5f;

        // 1) Esconde o boneco antigo (não dá para apagar objeto de dentro de uma instância de prefab).
        Transform old = root.Find(OldModelName);
        if (old != null)
            old.gameObject.SetActive(false);

        // 2) Modelo da Elisa (recriado do zero).
        Transform existing = root.Find(ModelName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.name = ModelName;
        model.transform.SetParent(root, false);
        // O PlayerController usa o primeiro filho com SkinnedMeshRenderer como visual (agachar);
        // fica logo depois do HoldPosition, antes do boneco antigo.
        model.transform.SetSiblingIndex(old != null ? old.GetSiblingIndex() : 1);
        model.transform.localRotation = Quaternion.identity;

        // O Animator que já vem no FBX ficaria disputando os ossos com o do Player: desligado.
        Animator inner = model.GetComponent<Animator>();
        if (inner != null)
            inner.enabled = false;
        foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            r.updateWhenOffscreen = true;

        // 3) Altura: Elisa com WorldHeight metros no mundo (o Player está em escala 0,6).
        float rootScale = Mathf.Abs(root.lossyScale.y);
        float modelHeight = ModelHeight(model);
        float scale = modelHeight > 0.05f ? WorldHeight / (modelHeight * rootScale) : 1f;
        model.transform.localScale = Vector3.one * scale;
        // Pés na base da cápsula (o pivô do modelo do Mixamo fica no chão).
        model.transform.localPosition = new Vector3(0f, bottom, 0f);

        // 4) Cápsula do tamanho da Elisa (antes media 1,8 m para um corpo de ~1 m). Base no mesmo lugar.
        float height = WorldHeight / rootScale * 1.02f;
        capsule.height = height;
        capsule.center = new Vector3(0f, bottom + height * 0.5f, 0f);
        capsule.radius = Mathf.Min(capsule.radius, height * 0.24f);

        // 5) Animator do Player com o Avatar da Elisa (o controller do Ato 3 continua).
        animator.avatar = avatar;
        animator.Rebind();

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(capsule);
        EditorUtility.SetDirty(model);
    }

    /// <summary>Altura do modelo (em espaço local dele) pelos ossos: sola até o topo da cabeça.</summary>
    static float ModelHeight(GameObject model)
    {
        Transform head = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith(":Head") || t.name == "Head");
        if (head == null)
            return 0f;
        float rootY = model.transform.position.y;
        float scale = Mathf.Abs(model.transform.lossyScale.y);
        return (head.position.y - rootY) / Mathf.Max(0.0001f, scale) * 1.12f;
    }
}
