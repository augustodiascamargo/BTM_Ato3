using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NPCs parados (trabalhadoras, destinatárias) às vezes nascem encostados em barris e caixotes do
/// cenário e a saia atravessava o objeto. Afasta o NPC só o necessário, ficando na malha de navegação.
/// </summary>
public static class BTMNpcClearance
{
    static readonly string[] PropWords = { "barril", "barrel", "caixote", "crate", "caixa", "box", "tambor", "drum" };

    public static void PushOutOfProps(Transform npc, float radius = 0.42f)
    {
        if (npc == null) return;
        Vector3 feet = npc.position;
        Vector3 push = Vector3.zero;

        foreach (Collider hit in Physics.OverlapSphere(feet + Vector3.up * 0.6f, radius + 1.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(npc) || npc.IsChildOf(hit.transform)) continue;
            if (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic) continue;
            if (!IsProp(hit.transform)) continue;
            push += Separation(feet, hit.bounds, radius);
        }

        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (renderer is SkinnedMeshRenderer || renderer is ParticleSystemRenderer) continue;
            if (renderer.transform.IsChildOf(npc) || !IsProp(renderer.transform, renderer)) continue;
            Bounds bounds = renderer.bounds;
            if (bounds.size.y < 0.25f || bounds.size.x > 2.5f || bounds.size.z > 2.5f) continue;
            if ((new Vector2(bounds.center.x - feet.x, bounds.center.z - feet.z)).sqrMagnitude > 9f) continue;
            push += Separation(feet, bounds, radius);
        }

        if (push.sqrMagnitude < 0.0004f) return;
        if (push.magnitude > 1.2f) push = push.normalized * 1.2f;
        Vector3 target = feet + push;
        if (NavMesh.SamplePosition(target, out NavMeshHit onMesh, 0.6f, NavMesh.AllAreas))
            target = new Vector3(onMesh.position.x, feet.y, onMesh.position.z);

        NavMeshAgent agent = npc.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(new Vector3(target.x, agent.nextPosition.y, target.z));
        else npc.position = target;
    }

    static bool IsProp(Transform item, Renderer renderer = null)
    {
        for (Transform t = item; t != null; t = t.parent)
            if (Matches(t.name)) return true;
        if (renderer == null) renderer = item.GetComponent<Renderer>();
        if (renderer != null)
            foreach (Material material in renderer.sharedMaterials)
                if (material != null && Matches(material.name)) return true;
        return false;
    }

    static bool Matches(string name)
    {
        string lower = name.ToLowerInvariant();
        foreach (string word in PropWords)
            if (lower.Contains(word)) return true;
        return false;
    }

    // Quanto empurrar (no plano do chão) para o círculo do NPC sair da caixa do objeto.
    static Vector3 Separation(Vector3 feet, Bounds bounds, float radius)
    {
        if (feet.y > bounds.max.y || feet.y + 1.6f < bounds.min.y) return Vector3.zero;
        float cx = Mathf.Clamp(feet.x, bounds.min.x, bounds.max.x);
        float cz = Mathf.Clamp(feet.z, bounds.min.z, bounds.max.z);
        Vector3 away = new Vector3(feet.x - cx, 0f, feet.z - cz);
        float distance = away.magnitude;
        if (distance >= radius) return Vector3.zero;
        if (distance < 0.001f)
        {
            away = new Vector3(feet.x - bounds.center.x, 0f, feet.z - bounds.center.z);
            if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
            // Dentro do objeto: sai pelo lado mais próximo.
            float exitX = bounds.extents.x - Mathf.Abs(feet.x - bounds.center.x);
            float exitZ = bounds.extents.z - Mathf.Abs(feet.z - bounds.center.z);
            return exitX < exitZ
                ? new Vector3(Mathf.Sign(away.x) * (exitX + radius), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(away.z) * (exitZ + radius));
        }
        return away / distance * (radius - distance);
    }
}
