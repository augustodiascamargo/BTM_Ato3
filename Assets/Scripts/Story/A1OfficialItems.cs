using UnityEngine;

internal static class A1OfficialItems
{
    private const string Folder = "FactoryStoryArt/";
    internal const string Mirror = "EspelhoDeMao";
    internal const string Necklace = "ColarDeElisa";

    internal static GameObject Create(string item, Transform parent)
    {
        var model = Resources.Load<GameObject>(Folder + item);
        return model != null ? Object.Instantiate(model, parent) : null;
    }

    internal static Transform ReplaceExhibit(Transform exhibit, string item, Quaternion rotation, float? surfaceHeight = null)
    {
        if (exhibit == null) return null;
        var original = exhibit.GetComponentsInChildren<MeshRenderer>();
        if (original.Length == 0) return null;

        var model = Create(item, exhibit);
        if (model == null) return null;
        model.name = item + "_Oficial";
        model.transform.rotation = rotation;

        var display = BoundsOf(original);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        var modelBounds = BoundsOf(renderers);
        model.transform.localScale *= LongestSide(display) / LongestSide(modelBounds);
        var fitted = BoundsOf(renderers);
        var offset = display.center - fitted.center;
        offset.y = (surfaceHeight ?? display.min.y) - fitted.min.y;
        model.transform.position += offset;
        foreach (var renderer in original) renderer.enabled = false;
        return model.transform;
    }

    internal static void WearNecklace(A1PlayerController player)
    {
        var animator = player.GetComponent<Animator>();
        if (animator == null || !animator.isHuman) return;
        var chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        if (chest == null || neck == null) return;
        var necklace = Create(Necklace, chest);
        if (necklace == null) return;
        necklace.name = "Colar_Elisa_Fabrica";
        var character = player.transform;
        var anchor = neck.position + character.TransformVector(new Vector3(0f, -.035f, .166f));
        necklace.transform.SetPositionAndRotation(anchor, character.rotation * Quaternion.Euler(12f, 180f, 0f));
        necklace.transform.localScale = Vector3.one * (character.lossyScale.y / chest.lossyScale.y);
    }

    internal static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static float LongestSide(Bounds bounds) => Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
}
