using UnityEngine;

public static class TeamModelSwap
{
    public const string SwappedName = "Modelo_Do_Time";

    public static bool IsSwapped(Animator animator) =>
        animator != null && animator.transform.Find(SwappedName) != null;

    public static Animator Driver(Animator animator)
    {
        if (animator.runtimeAnimatorController != null || animator.transform.parent == null) return animator;
        Animator parent = animator.transform.parent.GetComponentInParent<Animator>();
        return parent != null && parent.runtimeAnimatorController != null ? parent : animator;
    }

    public static GameObject Apply(Animator driver, GameObject prefab, float heightRatio = 1f, float targetHeight = 0f, float targetFoot = 0f)
    {
        if (driver == null || prefab == null || IsSwapped(driver)) return null;
        float oldFoot = targetFoot, oldHead = targetFoot + targetHeight;
        if (targetHeight <= 0f && (!FeetAndHead(driver, out oldFoot, out oldHead) || oldHead - oldFoot < 0.05f)) return null;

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

    public static bool HasDummyModel(Animator animator)
    {
        foreach (SkinnedMeshRenderer r in animator.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            if (r.enabled && r.sharedMesh != null && (r.sharedMesh.name.StartsWith("HumanM_") || r.sharedMesh.name.StartsWith("HumanF_")))
                return true;
        return false;
    }
}
