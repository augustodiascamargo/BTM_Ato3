using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(900)]
public sealed class BTMVisionFootprint : MonoBehaviour
{
    const int Rings = 5;
    const float Lift = 0.035f;

    MeshRenderer source;
    MeshFilter sourceFilter;
    MeshRenderer view;
    Mesh mesh;
    int segments;
    int outerStart;
    Vector3[] vertices;
    Vector3[] outer;

    public static void Attach(MeshRenderer cone, int segments, int rings)
    {
        if (cone == null) return;
        Transform existing = cone.transform.Find("Campo de visão no chão");
        BTMVisionFootprint footprint = existing != null ? existing.GetComponent<BTMVisionFootprint>() : null;
        if (footprint == null)
        {
            var go = new GameObject("Campo de visão no chão", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(cone.transform, false);
            footprint = go.AddComponent<BTMVisionFootprint>();
        }
        footprint.Setup(cone, segments, rings);
    }

    void Setup(MeshRenderer cone, int coneSegments, int coneRings)
    {
        source = cone;
        sourceFilter = cone.GetComponent<MeshFilter>();
        segments = coneSegments;
        outerStart = 1 + (coneRings - 1) * coneSegments;
        view = GetComponent<MeshRenderer>();
        view.shadowCastingMode = ShadowCastingMode.Off;
        view.receiveShadows = false;
        view.lightProbeUsage = LightProbeUsage.Off;
        view.reflectionProbeUsage = ReflectionProbeUsage.Off;
        if (mesh == null)
        {
            mesh = new Mesh { name = "Campo de visão no chão" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        vertices = new Vector3[1 + Rings * segments];
        outer = new Vector3[segments];
        var triangles = new int[segments * 3 + (Rings - 1) * segments * 6];
        int t = 0;
        for (int s = 0; s < segments; s++)
        {
            int next = (s + 1) % segments;
            triangles[t++] = 0; triangles[t++] = 1 + next; triangles[t++] = 1 + s;
        }
        for (int r = 0; r < Rings - 1; r++)
        {
            int near = 1 + r * segments, far = near + segments;
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                triangles[t++] = near + s; triangles[t++] = far + next; triangles[t++] = far + s;
                triangles[t++] = near + s; triangles[t++] = near + next; triangles[t++] = far + next;
            }
        }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = BTMVisionCone.BuildUVs(segments, Rings);
    }

    void LateUpdate()
    {
        if (source == null || sourceFilter == null || view == null) return;
        bool show = source.enabled && source.gameObject.activeInHierarchy;
        source.forceRenderingOff = true;
        view.enabled = show;
        view.sharedMaterial = source.sharedMaterial;
        if (!show) return;
        Mesh cone = sourceFilter.sharedMesh;
        if (cone == null || cone.vertexCount < outerStart + segments) return;

        Vector3[] coneVertices = cone.vertices;
        Matrix4x4 toWorld = source.transform.localToWorldMatrix;
        Vector3 centre = Vector3.zero;
        for (int s = 0; s < segments; s++)
        {
            outer[s] = toWorld.MultiplyPoint3x4(coneVertices[outerStart + s]);
            centre += outer[s];
        }
        centre /= segments;

        float floor = centre.y;
        Vector3 top = new Vector3(centre.x, source.transform.position.y, centre.z);
        if (Physics.Raycast(top, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            floor = hit.point.y;
        else
        {
            floor = float.MaxValue;
            foreach (Vector3 p in outer) floor = Mathf.Min(floor, p.y);
        }
        floor += Lift;
        centre.y = floor;

        Matrix4x4 toLocal = transform.worldToLocalMatrix;
        vertices[0] = toLocal.MultiplyPoint3x4(centre);
        for (int r = 0; r < Rings; r++)
        {
            float f = (r + 1f) / Rings;
            for (int s = 0; s < segments; s++)
            {
                Vector3 p = outer[s];
                p.y = floor;
                vertices[1 + r * segments + s] = toLocal.MultiplyPoint3x4(Vector3.Lerp(centre, p, f));
            }
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (source != null) source.forceRenderingOff = false;
        if (mesh != null) Destroy(mesh);
    }
}
