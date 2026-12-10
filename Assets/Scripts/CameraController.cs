using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Alvo e Distância")]
    public Transform target;
    public float distance = 5f;
    public float heightOffset = 1.5f;
    [Header("Alvo fixado")]
    public CombatLockOn lockOn;
    [Min(0f)] public float lockOnExtraDistance = 1f;
    private bool wasLocked;

    [Header("Colisão da Câmera")]
    [Tooltip("Raio do volume usado para manter a câmera fora das paredes.")]
    [Min(0.05f)] public float collisionRadius = 0.22f;
    [Tooltip("Pequena folga entre a câmera e a parede detectada.")]
    [Min(0f)] public float collisionPadding = 0.08f;
    [Tooltip("Velocidade para a câmera voltar à distância normal após sair de trás de uma parede.")]
    [Min(0.1f)] public float returnToDefaultSpeed = 5f;
    public LayerMask collisionLayers = Physics.DefaultRaycastLayers;

    [Header("Sensibilidade e Limites")]
    public float mouseSensitivity = 3f;
    public float minPitch = -20f;
    public float maxPitch = 60f;
    [Min(0f)] public float orbitSmoothTime = 0.045f;
    [Header("Agachamento e corrida")]
    [Min(0f)] public float crouchHeightReduction = 0.5f;
    [Min(0.01f)] public float heightSmoothTime = 0.12f;
    [Range(0f, 10f)] public float sprintFovIncrease = 3f;
    [Min(0.01f)] public float fovSmoothTime = 0.18f;

    private float yaw = 0f;
    private float pitch = 0f;
    private float currentDistance;
    private readonly RaycastHit[] cameraHits = new RaycastHit[32];
    private Camera view;
    private float baseFov, fovVelocity, currentHeight, heightVelocity;
    private float shownYaw, shownPitch, yawVelocity, pitchVelocity;
    private int skipMouseFrames = 2;
    private bool wasBlocked;

    public void SyncOrbitToCurrentTransform()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        shownYaw = yaw; shownPitch = pitch;
        yawVelocity = pitchVelocity = 0;
    }

    void Start()
    {
        SyncOrbitToCurrentTransform();
        currentDistance = distance;
        currentHeight = heightOffset;
        view = GetComponent<Camera>();
        if (view != null) baseFov = view.fieldOfView;
        if (target != null && lockOn == null)
        {
            lockOn = target.GetComponent<CombatLockOn>();
            if (lockOn == null) lockOn = target.gameObject.AddComponent<CombatLockOn>();
        }
        // Apenas este componente escreve na câmera quando os dois estiverem presentes.
        var legacy = GetComponent<ThirdPersonCamera>();
        if (legacy != null) legacy.enabled = false;
    }

    private void OnEnable() { skipMouseFrames = 2; SyncOrbitToCurrentTransform(); }
    private void OnApplicationFocus(bool focused) { skipMouseFrames = 2; wasBlocked = true; }

    void LateUpdate()
    {
        if (target == null) return;

        // Se o jornal estiver aberto, libera o cursor do mouse e congela a câmera
        if (PlayerController.IsGameplayBlocked || !Application.isFocused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            wasBlocked = true;
            return;
        }

        if (wasBlocked || Cursor.lockState != CursorLockMode.Locked)
        {
            SyncOrbitToCurrentTransform();
            skipMouseFrames = 2;
            wasBlocked = false;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        float sensitivity = mouseSensitivity * PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f);
        bool locked = lockOn != null && lockOn.CurrentTarget != null && !Act2BodySwapTransition.IsPlaying;
        if (wasLocked && !locked) { SyncOrbitToCurrentTransform(); skipMouseFrames = 2; }
        wasLocked = locked;
        if (skipMouseFrames > 0) skipMouseFrames--;
        else if (!locked)
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity;
        }
        if (locked)
        {
            Vector3 direction = lockOn.TargetPoint - (target.position + Vector3.up * currentHeight);
            if (direction.sqrMagnitude > 0.001f)
            {
                Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
                yaw = angles.y;
                pitch = Mathf.DeltaAngle(0f, angles.x);
            }
        }
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        shownYaw = Mathf.SmoothDampAngle(shownYaw, yaw, ref yawVelocity, orbitSmoothTime);
        shownPitch = Mathf.SmoothDampAngle(shownPitch, pitch, ref pitchVelocity, orbitSmoothTime);
        shownPitch = Mathf.Clamp(shownPitch, minPitch, maxPitch);
        Quaternion rotation = Quaternion.Euler(shownPitch, shownYaw, 0);
        PlayerController playerController = target.GetComponent<PlayerController>();
        float crouchOffset = playerController != null && playerController.IsCrouching ? crouchHeightReduction : 0f;
        currentHeight = Mathf.SmoothDamp(currentHeight, heightOffset - crouchOffset, ref heightVelocity, heightSmoothTime);
        if (view != null && !Act2BodySwapTransition.IsPlaying)
            view.fieldOfView = Mathf.SmoothDamp(view.fieldOfView,
                baseFov + (playerController != null && playerController.IsSprinting ? sprintFovIncrease : 0f), ref fovVelocity, fovSmoothTime);
        Vector3 targetPosition = target.position + Vector3.up * currentHeight;
        Vector3 backward = -(rotation * Vector3.forward).normalized;
        float requestedDistance = Mathf.Max(0.05f, distance + (locked ? lockOnExtraDistance : 0f));
        float safeDistance = requestedDistance;

        // Varre o volume da câmera do alvo até a posição desejada e ignora os
        // colisores do próprio personagem para não encurtar a órbita por causa dele.
        float radius = Mathf.Max(0.05f, collisionRadius);
        if (view != null && !view.orthographic)
        {
            float halfHeight = view.nearClipPlane * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            radius = Mathf.Max(radius, halfHeight * Mathf.Sqrt(1f + view.aspect * view.aspect));
        }
        int hitCount = Physics.SphereCastNonAlloc(
            targetPosition,
            radius,
            backward,
            cameraHits,
            requestedDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore);

        // Buffer cheio não garante que a parede mais próxima foi devolvida.
        RaycastHit[] hits = cameraHits;
        if (hitCount == cameraHits.Length)
        {
            hits = Physics.SphereCastAll(targetPosition, radius, backward, requestedDistance, collisionLayers, QueryTriggerInteraction.Ignore);
            hitCount = hits.Length;
        }

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null || IsPartOfTarget(hitCollider.transform))
                continue;

            safeDistance = Mathf.Min(safeDistance,
                Mathf.Max(0.03f, hits[i].distance - collisionPadding));
        }

        // Aproxima imediatamente para nunca atravessar a parede; o retorno à
        // distância padrão é suave para evitar trancos ao sair de corredores.
        if (safeDistance < currentDistance)
            currentDistance = safeDistance;
        else
            currentDistance = Mathf.MoveTowards(currentDistance, safeDistance,
                returnToDefaultSpeed * Time.deltaTime);

        Vector3 finalPosition = targetPosition + backward * currentDistance;

        transform.rotation = rotation;
        transform.position = finalPosition;
    }

    private bool IsPartOfTarget(Transform candidate)
    {
        return candidate == target || candidate.IsChildOf(target);
    }
}
