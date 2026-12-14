using UnityEngine;

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(CameraController))]
public sealed class Act3CameraCollision : MonoBehaviour
{
    [SerializeField] float radius = 0.28f;
    [SerializeField] float minDistance = 0.9f;
    [SerializeField] float padding = 0.12f;
    [SerializeField] float pullInSpeed = 30f;
    [SerializeField] float easeOutSpeed = 3.5f;

    CameraController orbit;
    float current = -1f;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake() => orbit = GetComponent<CameraController>();

    void LateUpdate()
    {
        if (orbit == null || !orbit.enabled || orbit.target == null)
        {
            current = -1f;
            return;
        }

        Vector3 back = -transform.forward;
        float wanted = orbit.distance;
        Vector3 pivot = transform.position - back * wanted;

        float allowed = wanted;
        int count = Physics.SphereCastNonAlloc(pivot, radius, back, hits, wanted, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hits[i];
            if (h.distance <= 0f || Ignore(h.collider))
                continue;
            allowed = Mathf.Min(allowed, h.distance - padding);
        }
        allowed = Mathf.Clamp(allowed, minDistance, wanted);

        if (current < 0f) current = allowed;
        float speed = allowed < current ? pullInSpeed : easeOutSpeed;
        current = Mathf.MoveTowards(current, allowed, speed * Time.unscaledDeltaTime);
        transform.position = pivot + back * current;
    }

    bool Ignore(Collider c)
    {
        Transform t = c.transform;
        if (orbit.target != null && (t == orbit.target || t.IsChildOf(orbit.target)))
            return true;
        if (c.GetComponentInParent<CharacterController>() != null || c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null)
            return true;
        Rigidbody body = c.attachedRigidbody;
        return body != null && !body.isKinematic;
    }
}
