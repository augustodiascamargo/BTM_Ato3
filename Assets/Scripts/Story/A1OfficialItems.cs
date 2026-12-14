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
        var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (chest == null) chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        if (chest == null || neck == null) return;
        var necklace = Create(Necklace, player.transform);
        if (necklace == null) return;
        necklace.name = "Colar_Elisa_Fabrica";
        necklace.transform.localScale = Vector3.one;
        necklace.AddComponent<A1NecklaceFit>().Configure(player, neck, chest);
    }

    internal static void FitNecklace(A1PlayerController player, Transform necklace, Transform neck, Transform chest)
    {
        var character = player.transform;
        float body = character.lossyScale.y;
        necklace.SetParent(character, true);
        necklace.localScale = Vector3.one;
        Vector3 forward = Vector3.ProjectOnPlane(character.forward, Vector3.up).normalized;
        float scale = necklace.lossyScale.y;
        float clasp = neck.position.y - .03f * body;
        float pendant = clasp - .23f * scale;
        float neckFront = .06f * body, chestFront = .1f * body;
        if (FrontOfBody(player.gameObject, neck.position, forward, clasp, out float measuredNeck))
            neckFront = measuredNeck;
        if (FrontOfBody(player.gameObject, neck.position, forward, pendant, out float measuredChest))
            chestFront = measuredChest;
        neckFront = Mathf.Clamp(neckFront, .035f * body, .085f * body) + .006f * body;
        chestFront = Mathf.Clamp(chestFront, neckFront, neckFront + .07f * body) + .008f * body;
        float tilt = Mathf.Clamp(Mathf.Atan2(chestFront - neckFront, .23f * scale) * Mathf.Rad2Deg, 0f, 32f);
        Vector3 anchor = new Vector3(neck.position.x, clasp, neck.position.z) + forward * neckFront;
        necklace.SetPositionAndRotation(anchor, Quaternion.LookRotation(forward) * Quaternion.Euler(tilt, 180f, 0f));
        necklace.SetParent(chest, true);
    }

    static bool FrontOfBody(GameObject body, Vector3 neck, Vector3 forward, float height, out float distance)
    {
        distance = 0f;
        bool found = false;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        var baked = new Mesh();
        foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || skin.sharedMesh == null || skin.GetComponentInParent<A1PlayerController>() == null) continue;
            if (skin.name.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                skin.name.IndexOf("cabelo", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            skin.BakeMesh(baked, true);
            var toWorld = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            foreach (var vertex in baked.vertices)
            {
                Vector3 point = toWorld.MultiplyPoint3x4(vertex);
                if (Mathf.Abs(point.y - height) > .025f) continue;
                Vector3 offset = point - neck;
                if (Mathf.Abs(Vector3.Dot(offset, right)) > .035f) continue;
                float front = Vector3.Dot(offset, forward);
                if (front < -.05f || front > .35f) continue;
                if (!found || front > distance) { distance = front; found = true; }
            }
        }
        Object.Destroy(baked);
        return found;
    }

    internal static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static float LongestSide(Bounds bounds) => Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
}
