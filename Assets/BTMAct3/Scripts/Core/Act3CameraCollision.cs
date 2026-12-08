using UnityEngine;

/// <summary>
/// Colisão da câmera de jogo do Ato 3. O CameraController do time só orbita a uma distância fixa e atravessa
/// pilares, máquinas e paredes da metalurgia. Este componente roda logo depois dele (e antes do tremor do Act3Juice):
/// lança uma esfera do ponto de foco até a câmera e, se bater em algo, traz a câmera para a frente do obstáculo.
/// Aproxima rápido (para nunca mostrar o interior de um objeto) e volta devagar (para não dar trancos).
/// Pessoas e objetos soltos não contam: guardas passando na frente não fazem a câmera pular.
/// </summary>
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

        // O CameraController põe a câmera em "foco - frente * distância"; daí sai o foco.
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
        // Personagens e peças soltas (corpos físicos que não são cenário) não empurram a câmera.
        if (c.GetComponentInParent<CharacterController>() != null || c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null)
            return true;
        Rigidbody body = c.attachedRigidbody;
        return body != null && !body.isKinematic;
    }
}
