using UnityEngine;

public static class BTMInteractionSight
{
    const float EndAllowance = 0.3f;
    const float SmallProp = 6f;

    public static bool Blocked(Vector3 origin, Collider target, Transform owner, Transform self)
    {
        if (target == null) return false;
        if (owner == null) owner = target.transform;
        Bounds area = target.bounds;
        Vector3 destination = area.center;
        Vector3 toTarget = destination - origin;
        float distance = toTarget.magnitude;
        if (distance < 0.05f) return false;
        area.Expand(0.3f);
        foreach (RaycastHit hit in Physics.RaycastAll(origin, toTarget / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Transform t = hit.transform;
            if (self != null && (t == self || t.IsChildOf(self))) continue;
            if (t == owner || t.IsChildOf(owner) || t.IsChildOf(target.transform)) continue;
            if (hit.collider is CharacterController || (hit.rigidbody != null && !hit.rigidbody.isKinematic)) continue;
            if (distance - hit.distance <= EndAllowance) continue;
            Bounds bounds = hit.collider.bounds;
            if (bounds.size.magnitude < SmallProp && bounds.Intersects(area)) continue;
            return true;
        }
        return false;
    }
}
