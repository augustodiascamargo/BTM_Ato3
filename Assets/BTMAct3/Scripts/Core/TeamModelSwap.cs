using UnityEngine;

/// <summary>
/// Troca o visual de um personagem pelo modelo do time sem mexer no que já funciona:
/// o boneco antigo continua lá (invisível), animado pelo mesmo Animator, então IA, pegar objeto e câmera
/// seguem com as mesmas referências. O modelo do time entra como filho, com o próprio Animator usando o
/// mesmo controlador, e a ponte Act2EthanAnimatorBridge copia os parâmetros (Speed, agachar, soco...).
/// A altura segue a do boneco (× heightRatio) e os pés ficam onde os pés dele estão, medidos pelos ossos.
/// </summary>
public static class TeamModelSwap
{
    public const string SwappedName = "Modelo_Do_Time";

    public static bool IsSwapped(Animator animator) =>
        animator != null && animator.transform.Find(SwappedName) != null;

    /// <summary>Animator que manda no corpo: se ele não tem controlador e um pai tem, quem manda é o pai.</summary>
    public static Animator Driver(Animator animator)
    {
        if (animator.runtimeAnimatorController != null || animator.transform.parent == null) return animator;
        Animator parent = animator.transform.parent.GetComponentInParent<Animator>();
        return parent != null && parent.runtimeAnimatorController != null ? parent : animator;
    }

    /// <param name="targetHeight">Se maior que zero, altura pé→cabeça (ossos) desejada, em vez da do boneco.</param>
    /// <param name="targetFoot">Com targetHeight: altura do chão (y) para os pés.</param>
    public static GameObject Apply(Animator driver, GameObject prefab, float heightRatio = 1f, float targetHeight = 0f, float targetFoot = 0f)
    {
        if (driver == null || prefab == null || IsSwapped(driver)) return null;
        float oldFoot = targetFoot, oldHead = targetFoot + targetHeight;
        if (targetHeight <= 0f && (!FeetAndHead(driver, out oldFoot, out oldHead) || oldHead - oldFoot < 0.05f)) return null;

        // Some o boneco (as malhas), o esqueleto dele continua animando por baixo.
        foreach (SkinnedMeshRenderer r in driver.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            r.enabled = false;

        GameObject model = Object.Instantiate(prefab, driver.transform);
        model.name = SwappedName;
        model.transform.position = driver.transform.position;
        model.transform.rotation = driver.transform.rotation;
        foreach (var fit in model.GetComponentsInChildren<Act3CharacterFit>()) Object.Destroy(fit);
        SetLayer(model, driver.gameObject.layer);

        Animator animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = driver.runtimeAnimatorController;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Update(0f);

        if (FeetAndHead(animator, out float newFoot, out float newHead) && newHead - newFoot > 0.05f)
        {
            model.transform.localScale *= (oldHead - oldFoot) * heightRatio / (newHead - newFoot);
            animator.Update(0f);
            FeetAndHead(animator, out newFoot, out newHead);
            model.transform.position += Vector3.up * (oldFoot - newFoot);
        }

        model.AddComponent<Act2EthanAnimatorBridge>().Bind(driver, animator);
        return model;
    }

    public static bool FeetAndHead(Animator animator, out float foot, out float head)
    {
        foot = head = 0f;
        if (animator == null || !animator.isHuman) return false;
        Transform l = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform r = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        Transform h = animator.GetBoneTransform(HumanBodyBones.Head);
        if (l == null || r == null || h == null) return false;
        foot = Mathf.Min(l.position.y, r.position.y);
        head = h.position.y;
        return true;
    }

    public static Bounds VisualBounds(Transform root)
    {
        Bounds b = default;
        bool any = false;
        foreach (SkinnedMeshRenderer r in root.GetComponentsInChildren<SkinnedMeshRenderer>(false))
        {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    /// <summary>Boneco de teste (HumanM/HumanF do pacote de animações) ainda visível.</summary>
    public static bool HasDummyModel(Animator animator)
    {
        foreach (SkinnedMeshRenderer r in animator.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            if (r.enabled && r.sharedMesh != null && (r.sharedMesh.name.StartsWith("HumanM_") || r.sharedMesh.name.StartsWith("HumanF_")))
                return true;
        return false;
    }
}
