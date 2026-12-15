using UnityEngine;

[DefaultExecutionOrder(950)]
public sealed class BTMCameraModelAim : MonoBehaviour
{
    Transform eye;
    Vector3 restPosition;
    Quaternion restRotation;
    Vector3 pivot;
    Vector3 lens;
    bool ready;

    public static BTMCameraModelAim Attach(Transform model, Transform eye)
    {
        if (model == null || eye == null) return null;
        var aim = model.GetComponent<BTMCameraModelAim>();
        if (aim == null) aim = model.gameObject.AddComponent<BTMCameraModelAim>();
        aim.Setup(eye);
        return aim;
    }

    void Setup(Transform viewer)
    {
        eye = viewer;
        restPosition = transform.position;
        restRotation = transform.rotation;
        Vector3 view = Flat(eye.forward);
        if (view == Vector3.zero) view = Vector3.forward;
        lens = view;
        Vector3 center = transform.position;
        float back = 0f;

        if (Sample(out Vector3[] points, out center))
        {
            float xx = 0f, zz = 0f, xz = 0f;
            foreach (Vector3 p in points)
            {
                float dx = p.x - center.x, dz = p.z - center.z;
                xx += dx * dx; zz += dz * dz; xz += dx * dz;
            }
            float angle = 0.5f * Mathf.Atan2(2f * xz, xx - zz);
            Vector3 axis = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-axis.z, 0f, axis.x);
            float along = 0f, across = 0f, min = 0f, max = 0f;
            foreach (Vector3 p in points)
            {
                Vector3 d = p - center;
                float a = Vector3.Dot(d, axis);
                along += a * a;
                across += Vector3.Dot(d, side) * Vector3.Dot(d, side);
                min = Mathf.Min(min, a);
                max = Mathf.Max(max, a);
            }

            if (along > across * 1.4f)
            {
                float plus = Free(center, axis), minus = Free(center, -axis);
                bool wallPlus = plus < 1.2f, wallMinus = minus < 1.2f;
                if (wallPlus != wallMinus) lens = wallPlus ? -axis : axis;
                else lens = Vector3.Dot(axis, view) >= 0f ? axis : -axis;
                back = (Vector3.Dot(lens, axis) > 0f ? -min : max) * 0.75f;
            }
        }

        pivot = center - lens * back;
        ready = true;
        LateUpdate();
    }

    bool Sample(out Vector3[] points, out Vector3 center)
    {
        points = null;
        center = transform.position;
        var filter = GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null || !mesh.isReadable) return Bounds(ref center);
        Vector3[] local = mesh.vertices;
        if (local.Length < 4) return Bounds(ref center);
        int step = Mathf.Max(1, local.Length / 600);
        points = new Vector3[(local.Length + step - 1) / step];
        Vector3 sum = Vector3.zero;
        for (int i = 0, j = 0; i < local.Length; i += step, j++)
        {
            points[j] = transform.TransformPoint(local[i]);
            sum += points[j];
        }
        center = sum / points.Length;
        return true;
    }

    bool Bounds(ref Vector3 center)
    {
        var renderer = GetComponent<Renderer>();
        if (renderer != null) center = renderer.bounds.center;
        return false;
    }

    float Free(Vector3 origin, Vector3 direction)
    {
        float best = 50f;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, 50f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform) ||
                hit.transform == eye || hit.transform.IsChildOf(eye))
                continue;
            best = Mathf.Min(best, hit.distance);
        }
        return best;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude < 0.0001f ? Vector3.zero : v.normalized;
    }

    void LateUpdate()
    {
        if (!ready || eye == null) return;
        Vector3 view = Flat(eye.forward);
        if (view == Vector3.zero) return;
        Quaternion turn = Quaternion.AngleAxis(Vector3.SignedAngle(lens, view, Vector3.up), Vector3.up);
        transform.SetPositionAndRotation(pivot + turn * (restPosition - pivot), turn * restRotation);
    }
}
