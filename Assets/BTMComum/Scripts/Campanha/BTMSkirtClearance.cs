using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(250)]
public sealed class BTMSkirtClearance : MonoBehaviour
{
    [Tooltip("Raio da saia em relação à altura da cápsula.")]
    [SerializeField] float radiusRatio = 0.19f;
    [Tooltip("Colisores maiores que isso (metros) são do mapa (paredes, pisos, escadas) e não empurram.")]
    [SerializeField] float maxPropSize = 4.5f;

    CharacterController body;
    readonly Collider[] hits = new Collider[16];

    public static void Ensure(GameObject player)
    {
        if (player == null) return;
        var cc = player.GetComponentInParent<CharacterController>();
        if (cc == null) cc = player.GetComponentInChildren<CharacterController>();
        if (cc != null && cc.GetComponent<BTMSkirtClearance>() == null)
            cc.gameObject.AddComponent<BTMSkirtClearance>();
    }

    void Awake() => body = GetComponent<CharacterController>();

    void LateUpdate()
    {
        if (body == null || !body.enabled || Time.deltaTime <= 0f) return;
        float scale = transform.lossyScale.y;
        float height = body.height * scale;
        float radius = Mathf.Max(body.radius * transform.lossyScale.x + 0.02f, height * radiusRatio);
        float bottom = body.bounds.min.y;
        Vector3 c = new Vector3(body.bounds.center.x, 0f, body.bounds.center.z);
        Vector3 low = new Vector3(c.x, bottom + 0.12f * height + radius, c.z);
        Vector3 high = new Vector3(c.x, bottom + 0.5f * height, c.z);
        if (high.y < low.y) high.y = low.y;

        int count = Physics.OverlapCapsuleNonAlloc(low, high, radius, hits, ~(1 << 2), QueryTriggerInteraction.Ignore);
        if (count == 0) return;
        Vector3 push = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Collider h = hits[i];
            if (h == null || h == body || h.transform.IsChildOf(transform)) continue;
            if (h.GetComponentInParent<CharacterController>() != null || h.GetComponentInParent<NavMeshAgent>() != null) continue;
            if (Physics.GetIgnoreCollision(h, body)) continue;
            Rigidbody rb = h.attachedRigidbody;
            if (rb != null && (rb.isKinematic ? rb.transform.parent != null : rb.linearVelocity.sqrMagnitude > 1f)) continue;
            Bounds b = h.bounds;
            if (b.size.x > maxPropSize || b.size.z > maxPropSize || b.size.y > maxPropSize) continue;
            if (b.max.y < bottom + 0.2f * height) continue;
            Vector3 flat = new Vector3(c.x - b.center.x, 0f, c.z - b.center.z);
            Vector3 nearest = h.ClosestPoint(new Vector3(c.x, Mathf.Clamp(b.center.y, low.y, high.y), c.z));
            Vector3 away = new Vector3(c.x - nearest.x, 0f, c.z - nearest.z);
            float dist = away.magnitude;
            if (dist < 0.0001f)
            {
                if (flat.sqrMagnitude < 0.0001f) continue;
                away = flat.normalized;
                dist = 0f;
            }
            else away /= dist;
            float depth = radius - dist;
            if (depth > 0f) push += away * depth;
        }
        if (push.sqrMagnitude < 0.000001f) return;
        push = Vector3.ClampMagnitude(push, 0.06f);
        body.Move(push);
    }
}
