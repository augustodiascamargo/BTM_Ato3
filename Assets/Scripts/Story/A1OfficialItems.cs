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
        necklace.SetParent(character, false);
        necklace.localPosition = Vector3.zero;
        necklace.localRotation = Quaternion.identity;
        necklace.localScale = Vector3.one;

        var renderers = necklace.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0) return;
        MeshRenderer chain = null;
        Bounds chainBounds = default;
        foreach (var renderer in renderers)
        {
            Bounds local = LocalBounds(necklace, renderer);
            if (chain == null || local.size.y > chainBounds.size.y) { chain = renderer; chainBounds = local; }
        }
        float pendantBottom = chainBounds.min.y;
        bool hasPendant = false;
        foreach (var renderer in renderers)
        {
            if (renderer == chain) continue;
            pendantBottom = Mathf.Min(pendantBottom, LocalBounds(necklace, renderer).min.y);
            hasPendant = true;
        }

        Vector3 forward = Vector3.ProjectOnPlane(character.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 axis = new Vector3(neck.position.x, 0f, neck.position.z);
        var surface = BodySurface(player.gameObject);

        float backY = neck.position.y + .035f * body;
        float frontY = neck.position.y - .05f * body;
        float back = Reach(surface, axis, -forward, right, backY, .03f, .12f * body, .05f * body);
        float front = Reach(surface, axis, forward, right, frontY, .035f, .2f * body, .075f * body);
        back = Mathf.Clamp(back, .03f * body, .09f * body) + .01f * body;
        front = Mathf.Clamp(front, .03f * body, .15f * body) + .012f * body;
        float along = back / (back + front);
        float crossY = Mathf.Lerp(backY, frontY, along);
        float side = Mathf.Max(
            Reach(surface, axis, right, forward, crossY, .03f, .12f * body, .055f * body),
            Reach(surface, axis, -right, forward, crossY, .03f, .12f * body, .055f * body));
        side = Mathf.Clamp(side, .035f * body, .085f * body) + .012f * body;

        Vector3 backPoint = axis + Vector3.up * backY - forward * back;
        Vector3 frontPoint = axis + Vector3.up * frontY + forward * front;
        float span = (frontPoint - backPoint).magnitude;
        float ellipse = Mathf.Sqrt(Mathf.Max(.3f, 1f - (2f * along - 1f) * (2f * along - 1f)));
        float widthScale = Mathf.Clamp(2f * side / ellipse / Mathf.Max(.001f, chainBounds.size.x * body), .8f, 2.6f);
        float lengthScale = Mathf.Clamp(span / Mathf.Max(.001f, chainBounds.size.y * body), .6f, 2.6f);
        frontPoint = backPoint + (frontPoint - backPoint).normalized * chainBounds.size.y * body * lengthScale;

        Transform ring = necklace;
        if (chain.transform != necklace)
        {
            ring = new GameObject("Corrente").transform;
            ring.SetParent(necklace, false);
            chain.transform.SetParent(ring, true);
        }
        Transform pendant = null;
        if (hasPendant && ring != necklace)
        {
            pendant = new GameObject("Pingente").transform;
            pendant.SetParent(necklace, false);
            pendant.localPosition = new Vector3(chainBounds.center.x, chainBounds.min.y, chainBounds.center.z);
            foreach (var renderer in renderers)
                if (renderer != chain && renderer.transform != necklace && !renderer.transform.IsChildOf(chain.transform))
                    renderer.transform.SetParent(pendant, true);
        }

        Vector3 up = (backPoint - frontPoint).normalized;
        Quaternion ringRotation = Quaternion.LookRotation(Vector3.Cross(right, up), up);
        Vector3 ringScale = new Vector3(widthScale, lengthScale, 1f);
        Vector3 top = new Vector3(chainBounds.center.x, chainBounds.max.y, chainBounds.center.z);
        if (ring == necklace)
        {
            necklace.localScale = ringScale;
            necklace.SetPositionAndRotation(backPoint - ringRotation * Vector3.Scale(top, ringScale) * body, ringRotation);
        }
        else
        {
            ring.localScale = ringScale;
            ring.SetPositionAndRotation(backPoint - ringRotation * Vector3.Scale(top, ringScale) * body, ringRotation);
        }

        if (pendant != null)
        {
            float length = Mathf.Max(.01f * body, (chainBounds.min.y - pendantBottom) * body);
            float low = Reach(surface, axis, forward, right, frontPoint.y - length, .035f, .25f * body, front - .012f * body);
            float lean = Mathf.Clamp((low + .012f * body - front) / length, 0f, Mathf.Sin(55f * Mathf.Deg2Rad));
            pendant.SetPositionAndRotation(frontPoint,
                Quaternion.LookRotation(-forward, Vector3.up) * Quaternion.Euler(Mathf.Asin(lean) * Mathf.Rad2Deg, 0f, 0f));
        }
        necklace.SetParent(chest, true);
    }

    static Bounds LocalBounds(Transform root, MeshRenderer renderer)
    {
        var filter = renderer.GetComponent<MeshFilter>();
        Bounds mesh = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : new Bounds();
        Matrix4x4 toRoot = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
        var result = new Bounds(toRoot.MultiplyPoint3x4(mesh.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = mesh.center + Vector3.Scale(mesh.extents,
                new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            result.Encapsulate(toRoot.MultiplyPoint3x4(corner));
        }
        return result;
    }

    static System.Collections.Generic.List<Vector3> BodySurface(GameObject body)
    {
        var points = new System.Collections.Generic.List<Vector3>();
        var baked = new Mesh();
        foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || skin.sharedMesh == null || NotBody(skin.name)) continue;
            skin.BakeMesh(baked, true);
            var toWorld = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            var vertices = baked.vertices;
            var materials = skin.sharedMaterials;
            var used = new bool[vertices.Length];
            for (int s = 0; s < baked.subMeshCount; s++)
            {
                if (s < materials.Length && materials[s] != null && NotBody(materials[s].name)) continue;
                foreach (int index in baked.GetIndices(s)) used[index] = true;
            }
            for (int i = 0; i < vertices.Length; i++)
                if (used[i]) points.Add(toWorld.MultiplyPoint3x4(vertices[i]));
        }
        Object.Destroy(baked);
        return points;
    }

    static bool NotBody(string name)
    {
        string lower = name.ToLowerInvariant();
        return lower.Contains("hair") || lower.Contains("cabelo") || lower.Contains("franja") || lower.Contains("eye") || lower.Contains("lash");
    }

    static float Reach(System.Collections.Generic.List<Vector3> points, Vector3 axis, Vector3 direction, Vector3 across,
        float height, float band, float limit, float fallback)
    {
        bool found = false;
        float best = 0f;
        foreach (var point in points)
        {
            if (Mathf.Abs(point.y - height) > .025f) continue;
            Vector3 offset = new Vector3(point.x - axis.x, 0f, point.z - axis.z);
            if (Mathf.Abs(Vector3.Dot(offset, across)) > band) continue;
            float distance = Vector3.Dot(offset, direction);
            if (distance < -.02f || distance > limit) continue;
            if (!found || distance > best) { best = distance; found = true; }
        }
        return found ? best : fallback;
    }

    internal static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static float LongestSide(Bounds bounds) => Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
}
