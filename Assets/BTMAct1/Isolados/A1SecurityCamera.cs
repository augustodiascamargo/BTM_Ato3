using UnityEngine;
using UnityEngine.Rendering;

public class A1SecurityCamera : MonoBehaviour
{
    public static Transform AlarmedPlayer { get; private set; }

    // Câmeras ligadas na cena: a HUD do Ato 1 mostra o ícone de câmera só quando há alguma.
    private static readonly System.Collections.Generic.HashSet<A1SecurityCamera> activeCameras =
        new System.Collections.Generic.HashSet<A1SecurityCamera>();
    public static bool AnyActive => activeCameras.Count > 0;

    /// <summary>Alguma câmera ligada está vendo o jogador agora (acende o ícone da HUD).</summary>
    public static bool AnySeesPlayer
    {
        get
        {
            foreach (A1SecurityCamera camera in activeCameras)
                if (camera != null && camera.isSeeingPlayer) return true;
            return false;
        }
    }

    private void OnEnable() => activeCameras.Add(this);
    private void OnDisable() { activeCameras.Remove(this); isSeeingPlayer = false; }

    public static void ResetForNewRun()
    {
        AlarmedPlayer = null;
    }

    public static void DisableAllInScene()
    {
        A1SecurityCamera[] cameras = FindObjectsOfType<A1SecurityCamera>();
        foreach (A1SecurityCamera camera in cameras)
        {
            if (camera == null)
                continue;
            Transform visibleCone = camera.transform.Find("Campo de visão");
            if (visibleCone != null)
                visibleCone.gameObject.SetActive(false);
            if (camera.indicatorRenderer != null)
                camera.indicatorRenderer.enabled = false;
            camera.isSeeingPlayer = false;
            camera.detectedFor = 0;
            camera.enabled = false;
        }
    }

    [SerializeField, Min(1f)]
    private float viewDistance = 27f;
    [SerializeField, Range(10f, 150f)]
    private float viewAngle = 68f;
    [SerializeField, Min(0.1f)]
    private float detectionSeconds = 3f;
    [SerializeField, Range(0.1f, 1f)]
    private float crouchingViewDistanceMultiplier = 0.55f;
    [SerializeField, Min(0.1f)]
    private float crouchedTargetHeight = 0.45f;
    [SerializeField, Range(0f, 60f)]
    private float sweepAngle = 32f;
    [SerializeField, Min(0.05f)]
    private float sweepSpeed = 0.125f;
    private Transform player;
    private A1PlayerHealth playerHealth;
    private MeshRenderer coneRenderer;
    private Mesh coneMesh;
    private Renderer indicatorRenderer;
    private Material coneMaterial;
    private Quaternion scanCenterRotation;
    private float scanPhaseOffset;
    private float detectedFor;
    private bool detectionDamageApplied;
    private bool isSeeingPlayer;
    private float nextPlayerSearch;
    private float nextConeOcclusionUpdate;
    private Bounds forbiddenViewBounds;
    private bool hasForbiddenViewBounds;
    // Opacidades maiores que as originais (0,045 / 0,10 / 0,16): o campo de visão quase não aparecia.
    private static readonly Color SafeColor = new Color(0.30f, 0.68f, 0.59f, 0.13f);
    private static readonly Color SuspiciousColor = new Color(1f, 0.68f, 0.15f, 0.2f);
    private static readonly Color AlertColor = new Color(1f, 0.16f, 0.08f, 0.28f);
    public float ExposureProgress => isSeeingPlayer && player != null && detectionSeconds > 0f ? Mathf.Clamp01(detectedFor / detectionSeconds) : 0f;

    public static float GetPlayerExposure(Transform targetPlayer)
    {
        if (targetPlayer == null)
            return 0f;
        A1SecurityCamera[] cameras = FindObjectsOfType<A1SecurityCamera>();
        float exposure = 0f;
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].isActiveAndEnabled && cameras[i].player == targetPlayer)
                exposure = Mathf.Max(exposure, cameras[i].ExposureProgress);
        }

        return exposure;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAlarm()
    {
        ResetForNewRun();
    }

    public void Configure(float distance, float angle, float seconds)
    {
        viewDistance = distance;
        viewAngle = angle;
        detectionSeconds = seconds;
        BuildVisibleCone();
    }

    public void SetIndicator(Renderer indicator)
    {
        indicatorRenderer = indicator;
    }

    public void SetForbiddenViewBounds(Bounds bounds)
    {
        forbiddenViewBounds = bounds;
        hasForbiddenViewBounds = true;
        UpdateConeOcclusion();
    }

    private void Awake()
    {
        scanCenterRotation = transform.rotation;
        scanPhaseOffset = Random.Range(0f, Mathf.PI * 2f);
        BuildVisibleCone();
    }

    private void Update()
    {
        float sweep = Mathf.Sin(Time.time * sweepSpeed * Mathf.PI * 2f + scanPhaseOffset) * sweepAngle;
        transform.rotation = Quaternion.AngleAxis(sweep, Vector3.up) * scanCenterRotation;
        if (player == null && Time.time >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.time + 1f;
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null)
                playerObject = GameObject.Find("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<A1PlayerHealth>();
            }
        }

        bool seesPlayer = player != null && CanSeePlayer();
        isSeeingPlayer = seesPlayer;
        if (!seesPlayer || playerHealth == null || playerHealth.IsDead)
        {
            isSeeingPlayer = false;
            detectedFor = 0f;
            detectionDamageApplied = false;
            SetConeColor(SafeColor);
            return;
        }

        detectedFor += Time.deltaTime;
        bool fullyDetected = detectedFor >= detectionSeconds;
        SetConeColor(fullyDetected ? AlertColor : SuspiciousColor);
        if (detectedFor >= detectionSeconds)
        {
            if (AlarmedPlayer == null)
                AlarmedPlayer = player;
            if (!detectionDamageApplied)
            {
                playerHealth.HandleSecurityDetection(1f);
                detectionDamageApplied = true;
            }
        }
    }

    private void LateUpdate()
    {
        // Atualiza o limite com o movimento da câmera para o cone terminar nas paredes.
        if (Time.time >= nextConeOcclusionUpdate && coneMesh != null)
        {
            nextConeOcclusionUpdate = Time.time + 0.12f;
            UpdateConeOcclusion();
        }
    }

    private bool CanSeePlayer()
    {
        Vector3 eye = transform.position + transform.forward * 0.42f;
        A1PlayerController playerController = player.GetComponent<A1PlayerController>();
        bool playerIsCrouching = playerController != null && playerController.IsCrouching;
        float targetHeight = playerIsCrouching ? crouchedTargetHeight : 1f;
        float effectiveViewDistance = playerIsCrouching ? viewDistance * crouchingViewDistanceMultiplier : viewDistance;
        var body = player.GetComponent<CharacterController>();
        // Aim inside the actual capsule, including its center offset and crouch.
        // A fixed offset above the root can miss a correctly sized character.
        Vector3 target = body != null
            ? body.bounds.center + Vector3.up * (body.bounds.extents.y * .35f)
            : player.position + Vector3.up * targetHeight;
        if (hasForbiddenViewBounds && forbiddenViewBounds.Contains(target))
            return false;
        Vector3 toPlayer = target - eye;
        float distance = toPlayer.magnitude;
        if (distance > effectiveViewDistance)
            return false;
        if (toPlayer.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f)
            return false;
        if (!Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return false;
        return hit.transform == player || hit.transform.IsChildOf(player);
    }

    private void BuildVisibleCone()
    {
        Transform existing = transform.Find("Campo de visão");
        GameObject cone = existing != null ? existing.gameObject : new GameObject("Campo de visão", typeof(MeshFilter), typeof(MeshRenderer));
        if (existing == null)
            cone.transform.SetParent(transform, false);
        // Compensa a escala da carcaça para manter o cone redondo e com alcance correto.
        cone.transform.localScale = new Vector3(
            1f / Mathf.Max(0.01f, transform.localScale.x),
            1f / Mathf.Max(0.01f, transform.localScale.y),
            1f / Mathf.Max(0.01f, transform.localScale.z));
        coneMesh = new Mesh
        {
            name = "Setor de visão da câmera"
        };
        const int segments = 48;
        const int rings = 8;
        const float apexOffset = 0.5f;
        float scale = Mathf.Max(0.01f, cone.transform.lossyScale.x);
        float localRange = viewDistance / scale;
        int ringVertexCount = rings * segments;
        Vector3[] vertices = new Vector3[1 + ringVertexCount];
        int[] triangles = new int[(segments + (rings - 1) * segments * 2) * 3];
        vertices[0] = Vector3.forward * apexOffset;
        float halfAngle = viewAngle * 0.5f * Mathf.Deg2Rad;
        for (int ring = 0; ring < rings; ring++)
        {
            float fraction = (ring + 1f) / rings;
            for (int segment = 0; segment < segments; segment++)
            {
                float around = segment * Mathf.PI * 2f / segments;
                int index = 1 + ring * segments + segment;
                Vector3 rayDirection = new Vector3(Mathf.Cos(around) * Mathf.Sin(halfAngle), Mathf.Sin(around) * Mathf.Sin(halfAngle), Mathf.Cos(halfAngle));
                vertices[index] = vertices[0] + rayDirection * localRange * fraction;
            }
        }

        int triangle = 0;
        for (int segment = 0; segment < segments; segment++)
        {
            int next = (segment + 1) % segments;
            triangles[triangle++] = 0;
            triangles[triangle++] = 1 + segment;
            triangles[triangle++] = 1 + next;
        }

        for (int ring = 0; ring < rings - 1; ring++)
        {
            int nearRing = 1 + ring * segments;
            int farRing = nearRing + segments;
            for (int segment = 0; segment < segments; segment++)
            {
                int next = (segment + 1) % segments;
                triangles[triangle++] = nearRing + segment;
                triangles[triangle++] = farRing + segment;
                triangles[triangle++] = farRing + next;
                triangles[triangle++] = nearRing + segment;
                triangles[triangle++] = farRing + next;
                triangles[triangle++] = nearRing + next;
            }
        }

        coneMesh.vertices = vertices;
        coneMesh.triangles = triangles;
        coneMesh.RecalculateNormals();
        MeshFilter filter = cone.GetComponent<MeshFilter>();
        if (filter.sharedMesh != null)
            Destroy(filter.sharedMesh);
        filter.sharedMesh = coneMesh;
        coneRenderer = cone.GetComponent<MeshRenderer>();
        coneRenderer.shadowCastingMode = ShadowCastingMode.Off;
        coneRenderer.receiveShadows = false;
        if (coneMaterial == null)
            coneMaterial = CreateTransparentMaterial(SafeColor);
        else
            coneMaterial.color = SafeColor;
        coneRenderer.sharedMaterial = coneMaterial;
        UpdateConeOcclusion();
    }

    private void UpdateConeOcclusion()
    {
        if (coneMesh == null)
            return;
        const int segments = 48;
        const int rings = 8;
        const float apexOffset = 0.5f;
        Transform coneTransform = transform.Find("Campo de visão");
        float scale = coneTransform != null ? Mathf.Max(0.01f, coneTransform.lossyScale.x) : 1f;
        float localRange = viewDistance / scale;
        float halfAngle = viewAngle * 0.5f * Mathf.Deg2Rad;
        Vector3[] vertices = coneMesh.vertices;
        Vector3 origin = transform.position + transform.forward * apexOffset;
        for (int segment = 0; segment < segments; segment++)
        {
            float around = segment * Mathf.PI * 2f / segments;
            Vector3 localDirection = new Vector3(Mathf.Cos(around) * Mathf.Sin(halfAngle), Mathf.Sin(around) * Mathf.Sin(halfAngle), Mathf.Cos(halfAngle));
            Vector3 worldDirection = transform.TransformDirection(localDirection).normalized;
            float allowedDistance = viewDistance;
            Vector3 castOrigin = origin;
            float travelled = 0f;
            // Ignora o corpo/lente da própria câmera caso o raio comece dentro deles.
            for (int hitCount = 0; hitCount < 4 && travelled < viewDistance; hitCount++)
            {
                if (!Physics.Raycast(castOrigin, worldDirection, out RaycastHit hit, viewDistance - travelled, ~0, QueryTriggerInteraction.Ignore))
                    break;
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    float skip = hit.distance + 0.02f;
                    travelled += skip;
                    castOrigin += worldDirection * skip;
                    continue;
                }

                allowedDistance = travelled + hit.distance;
                break;
            }

            if (hasForbiddenViewBounds && forbiddenViewBounds.IntersectRay(new Ray(origin, worldDirection), out float boundsEntry) && boundsEntry >= 0f && boundsEntry < allowedDistance)
                allowedDistance = boundsEntry;
            float allowedLocalDistance = Mathf.Min(localRange, allowedDistance / scale);
            for (int ring = 0; ring < rings; ring++)
            {
                float fraction = (ring + 1f) / rings;
                int vertexIndex = 1 + ring * segments + segment;
                vertices[vertexIndex] = Vector3.forward * apexOffset + localDirection * allowedLocalDistance * fraction;
            }
        }

        coneMesh.vertices = vertices;
        coneMesh.RecalculateBounds();
    }

    private void SetConeColor(Color color)
    {
        if (coneMaterial != null)
            coneMaterial.color = color;
        if (indicatorRenderer != null)
        {
            Material indicatorMaterial = indicatorRenderer.material;
            indicatorMaterial.color = color;
            if (indicatorMaterial.HasProperty("_EmissionColor"))
            {
                indicatorMaterial.EnableKeyword("_EMISSION");
                indicatorMaterial.SetColor("_EmissionColor", color * 1.5f);
            }
        }
    }

    private static Material CreateTransparentMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader)
        {
            color = color,
            renderQueue = 3000
        };
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend"))
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);
        material.SetInt("_Cull", (int)CullMode.Off);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return material;
    }
}
