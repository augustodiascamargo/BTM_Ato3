using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Act2EthanPlayerVisual
{
    private const string SceneName = "Primeira Parte";
    private const string EthanResourcePath = "Characters/EthanVisual";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;

        var player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        var animator = player.GetComponent<Animator>();
        if (animator == null) return;

        // Se o prefab novo já está na cena, apenas garante configuração e referências.
        // O Ethan_Rigged antigo pode continuar salvo na cena; nesse caso ele será
        // desativado abaixo e substituído pelo prefab corrigido dos Resources.
        bool hasEthanVisual = player.transform.Find("EthanVisual") != null;
        if (hasEthanVisual && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman)
        {
            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            EnsureSameAnimatorOnly(player, animator);
            player.GetComponent<PlayerPickup>()?.RefreshAnimatorReferences();
            return;
        }

        // Fallback em runtime caso a cena ainda esteja com o modelo temporário.
        var prefab = Resources.Load<GameObject>(EthanResourcePath);
        if (prefab == null) return;

        var sourceAnimator = prefab.GetComponent<Animator>();
        if (sourceAnimator == null || sourceAnimator.avatar == null || !sourceAnimator.avatar.isValid || !sourceAnimator.avatar.isHuman)
            return;

        float preservedLocalY = -1.58f;
        var oldRenderers = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var visualRoots = new HashSet<Transform>();
        foreach (var renderer in oldRenderers)
        {
            Transform root = renderer.transform;
            while (root.parent != null && root.parent != player.transform) root = root.parent;
            if (root != player.transform) visualRoots.Add(root);
            if (renderer.rootBone != null)
            {
                root = renderer.rootBone;
                while (root.parent != null && root.parent != player.transform) root = root.parent;
                if (root != player.transform) visualRoots.Add(root);
            }
        }

        foreach (var root in visualRoots)
        {
            if (root.name != "EthanVisual" && root.name != "Ethan_Rigged")
                preservedLocalY = root.localPosition.y;
        }

        var oldVisual = new GameObject("Ethan_VisualAnterior_Desativado");
        SceneManager.MoveGameObjectToScene(oldVisual, scene);
        foreach (var root in visualRoots)
            root.SetParent(oldVisual.transform, true);
        oldVisual.SetActive(false);

        var instance = Object.Instantiate(prefab, player.transform, false);
        instance.name = "EthanVisual";
        instance.transform.localPosition = new Vector3(0f, preservedLocalY, 0f);
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        SetLayerRecursively(instance, player.gameObject.layer);

        // Unifica em um único Animator no Player para preservar Attack, IK e troca de corpo.
        var childAnimator = instance.GetComponent<Animator>();
        if (childAnimator != null)
            Object.DestroyImmediate(childAnimator);

        animator.avatar = sourceAnimator.avatar;
        if (sourceAnimator.runtimeAnimatorController != null && animator.runtimeAnimatorController == null)
            animator.runtimeAnimatorController = sourceAnimator.runtimeAnimatorController;
        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Rebind();
        animator.Update(0f);

        player.GetComponent<PlayerPickup>()?.RefreshAnimatorReferences();
    }

    private static void EnsureSameAnimatorOnly(PlayerController player, Animator primaryAnimator)
    {
        foreach (var candidate in player.GetComponentsInChildren<Animator>(true))
        {
            if (candidate != null && candidate != primaryAnimator)
                Object.Destroy(candidate);
        }
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}

public sealed class Act2EthanAnimatorBridge : MonoBehaviour
{
    private Animator source;
    private Animator target;
    private int speedId = Animator.StringToHash("Speed");
    private int crouchSpeedId = Animator.StringToHash("CrouchSpeed");
    private int crouchingId = Animator.StringToHash("IsCrouching");
    private int jumpingId = Animator.StringToHash("IsJumping");
    private int attackId = Animator.StringToHash("Attack");
    private bool attackTriggeredForCurrentTransition;

    public void Bind(Animator sourceAnimator, Animator targetAnimator)
    {
        source = sourceAnimator;
        target = targetAnimator;
    }

    private void LateUpdate()
    {
        if (source == null || target == null || !target.isActiveAndEnabled) return;
        if (Has(target, speedId)) target.SetFloat(speedId, source.GetFloat(speedId));
        if (Has(target, crouchSpeedId)) target.SetFloat(crouchSpeedId, source.GetFloat(crouchSpeedId));
        if (Has(target, crouchingId)) target.SetBool(crouchingId, source.GetBool(crouchingId));
        if (Has(target, jumpingId)) target.SetBool(jumpingId, source.GetBool(jumpingId));

        bool enteringAttack = source.IsInTransition(0) && source.GetNextAnimatorStateInfo(0).IsName("HumanM@Attack1H01_L");
        if (enteringAttack)
        {
            if (!attackTriggeredForCurrentTransition && Has(target, attackId))
            {
                target.SetTrigger(attackId);
                attackTriggeredForCurrentTransition = true;
            }
        }
        else
        {
            attackTriggeredForCurrentTransition = false;
        }
    }

    private static bool Has(Animator animator, int id)
    {
        foreach (var parameter in animator.parameters)
            if (parameter.nameHash == id) return true;
        return false;
    }
}
