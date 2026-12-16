using UnityEngine;
using UnityEngine.Rendering;

public class SecurityCamera : MonoBehaviour
{
    private static readonly System.Collections.Generic.HashSet<SecurityCamera> activeCameras = new System.Collections.Generic.HashSet<SecurityCamera>();
    public bool SeesPlayer { get; private set; }
    public static bool MuseumCameraSeesPlayer
    {
        get
        {
            foreach (var camera in activeCameras)
                if (camera != null && camera.museumMode && camera.SeesPlayer) return true;
            return false;
        }
    }
    private void OnEnable() => activeCameras.Add(this);
    private void OnDisable() { activeCameras.Remove(this); SeesPlayer = false; }
    public static Transform AlarmedPlayer { get; private set; }

    [SerializeField, Min(1f)] private float viewDistance = 27f;
    [SerializeField, Range(10f, 150f)] private float viewAngle = 68f;
    [SerializeField, Min(0.1f)] private float detectionSeconds = 5f;
    [SerializeField, Range(0f, 90f)] private float sweepAngle = 32f;
    [SerializeField, Min(0.05f)] private float sweepSpeed = 0.12f;
    [SerializeField, Min(0f)] private float endpointPause = 0.7f;
    [SerializeField] private bool museumMode;
    private static readonly Color museumBeamColor = BTMVisionCone.Calm;
    private static readonly Color museumWatchColor = BTMVisionCone.Watching;

    public void ConfigureMuseum(float distance, float angle, float seconds)
    {
        museumMode = true;
        Configure(distance, angle, seconds);
        if (coneRenderer != null) coneRenderer.enabled = true;
        if (coneMaterial != null) coneMaterial.color = museumBeamColor;
    }

    private Transform player;
    private PlayerHealth playerHealth;
    private MeshRenderer coneRenderer;
    private Mesh coneMesh;
    private Renderer indicatorRenderer;
    private Material coneMaterial;
    private Quaternion scanCenterRotation;
    private float scanPhaseOffset;
    private float detectedFor;
    private float nextPlayerSearch;
    private float nextConeOcclusionUpdate;
    private Bounds forbiddenViewBounds;
    private bool hasForbiddenViewBounds;
    private Transform mountedHousing;
    private float eyeOffset = 0.5f;

    public void BindToHousing(Transform housing)
    {
        mountedHousing = housing;
        eyeOffset = 0f;
        if (transform.IsChildOf(housing))
            transform.SetParent(housing.parent, true);
        scanCenterRotation = transform.rotation;
        BuildVisibleCone();
        BTMCameraModelAim.Attach(housing, transform);
    }

    private bool IsOwnCollider(Transform candidate)
    {
        return candidate == transform || candidate.IsChildOf(transform) ||
            (mountedHousing != null && (candidate == mountedHousing || candidate.IsChildOf(mountedHousing)));
    }

    private static readonly Color SafeColor = BTMVisionCone.Calm;
    private static readonly Color AlertColor = BTMVisionCone.Alert;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAlarm()
    {
        AlarmedPlayer = null;
        activeCameras.Clear();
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
        float cycleDuration = 1f / Mathf.Max(0.01f, sweepSpeed);
        float phase = Mathf.Repeat(
            Time.time / cycleDuration + scanPhaseOffset / (Mathf.PI * 2f), 1f);
        float pauseFraction = Mathf.Clamp(endpointPause / cycleDuration, 0f, 0.24f);
        float travelFraction = (1f - 2f * pauseFraction) * 0.5f;
        float sweep;
        if (phase < pauseFraction)
        {
            sweep = -sweepAngle;
        }
        else if (phase < pauseFraction + travelFraction)
        {
            float t = Mathf.InverseLerp(pauseFraction, pauseFraction + travelFraction, phase);
            sweep = Mathf.Lerp(-sweepAngle, sweepAngle, t * t * (3f - 2f * t));
        }
        else if (phase < pauseFraction * 2f + travelFraction)
        {
            sweep = sweepAngle;
        }
        else
        {
            float t = Mathf.InverseLerp(pauseFraction * 2f + travelFraction, 1f, phase);
            sweep = Mathf.Lerp(sweepAngle, -sweepAngle, t * t * (3f - 2f * t));
        }
        Quaternion sweepRotation = Quaternion.AngleAxis(sweep, Vector3.up) * scanCenterRotation;
        transform.rotation = sweepRotation;

        if (player == null && Time.time >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.time + 1f;
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null)
                playerObject = GameObject.Find("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerHealth = playerObject.GetComponent<PlayerHealth>();
            }
        }

        bool seesPlayer = player != null && CanSeePlayer();
        SeesPlayer = seesPlayer;
        if (museumMode)
        {
            var mission = Act2MissionFlow.Instance;
            bool stealthPhase = (Act2StealthMeter.Instance != null && Act2StealthMeter.Instance.IsActive) ||
                (mission != null && !mission.IsFailed && !mission.IsComplete && mission.IsPerformingSuspiciousAction);
            if (coneRenderer != null && coneRenderer.enabled != stealthPhase) coneRenderer.enabled = stealthPhase;
            SetConeColor(seesPlayer ? museumWatchColor : museumBeamColor);
            bool suspicious = seesPlayer && mission != null && !mission.IsFailed && !mission.IsComplete &&
                mission.IsPerformingSuspiciousAction && !Act2BodySwapTransition.IsPlaying && !Act2Inventory.IsOpen &&
                (!PickupToastUI.IsOpen || PickupToastUI.IsLiveConversation);
            if (!suspicious) return;

            float rangeFraction = Mathf.Clamp01(Vector3.Distance(transform.position, player.position) / viewDistance);
            float proximity = Mathf.Lerp(1.45f, 1f, rangeFraction);
            Act2StealthMeter.Instance?.ReportCameraExposure(Time.deltaTime * proximity / Mathf.Max(0.1f, detectionSeconds));
            return;
        }
        if (seesPlayer && AlarmedPlayer == null)
            AlarmedPlayer = player;
        SetConeColor(seesPlayer ? AlertColor : SafeColor);

        if (!seesPlayer || playerHealth == null || playerHealth.IsDead)
        {
            detectedFor = 0f;
            return;
        }

        detectedFor += Time.deltaTime;
        if (detectedFor >= detectionSeconds)
            playerHealth.TriggerSecurityGameOver();
    }

    private void LateUpdate()
    {
        if (Time.time >= nextConeOcclusionUpdate && coneMesh != null)
        {
            nextConeOcclusionUpdate = Time.time + 0.12f;
            UpdateConeOcclusion();
        }
    }

    private bool CanSeePlayer()
    {
        if (museumMode && Act2FinalMuseumGameplay.IsRevoltsSafeZone(player.position)) return false;
        if (Act2HidingSpot.IsHidden)
            return false;
        Vector3 eye = transform.position + transform.forward * eyeOffset;
        var body = player.GetComponent<CharacterController>();
        Vector3 target = body != null ? body.bounds.center : player.position + Vector3.up * 1.0f;
        if (hasForbiddenViewBounds && forbiddenViewBounds.Contains(target))
            return false;
        Vector3 toPlayer = target - eye;
        float distance = toPlayer.magnitude;
        if (distance > viewDistance)
            return false;

        if (toPlayer.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f)
            return false;

        foreach (var hit in Physics.RaycastAll(eye, toPlayer.normalized, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsOwnCollider(hit.transform) ||
                hit.transform == player || hit.transform.IsChildOf(player)) continue;
            return false;
        }
        return true;
    }

    private void BuildVisibleCone()
    {
        Transform existing = transform.Find("Campo de visão");
        GameObject cone = existing != null
            ? existing.gameObject
            : new GameObject("Campo de visão", typeof(MeshFilter), typeof(MeshRenderer));
        if (existing == null)
            cone.transform.SetParent(transform, false);
        foreach (Collider collider in cone.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
            Destroy(collider);
        }
        cone.transform.localScale = new Vector3(
            1f / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x)),
            1f / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y)),
            1f / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.z)));

        coneMesh = new Mesh { name = "Setor de visão da câmera" };
        const int segments = 48;
        const int rings = 8;
        float apexOffset = eyeOffset;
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
                Vector3 rayDirection = new Vector3(
                    Mathf.Cos(around) * Mathf.Sin(halfAngle),
                    Mathf.Sin(around) * Mathf.Sin(halfAngle),
                    Mathf.Cos(halfAngle));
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
        coneMesh.uv = BTMVisionCone.BuildUVs(segments, rings);
        coneMesh.RecalculateNormals();
        MeshFilter filter = cone.GetComponent<MeshFilter>();
        if (filter.sharedMesh != null)
            Destroy(filter.sharedMesh);
        filter.sharedMesh = coneMesh;
        coneRenderer = cone.GetComponent<MeshRenderer>();
        coneRenderer.enabled = true;
        coneRenderer.shadowCastingMode = ShadowCastingMode.Off;
        coneRenderer.receiveShadows = false;
        Color beamColor = museumMode ? museumBeamColor : SafeColor;
        if (coneMaterial == null)
            coneMaterial = BTMVisionCone.CreateMaterial(beamColor);
        else
            coneMaterial.color = beamColor;
        coneRenderer.sharedMaterial = coneMaterial;
        BTMVisionFootprint.Attach(coneRenderer, segments, rings);
        UpdateConeOcclusion();
    }

    private void UpdateConeOcclusion()
    {
        if (coneMesh == null)
            return;

        const int segments = 48;
        const int rings = 8;
        float apexOffset = eyeOffset;
        Transform coneTransform = transform.Find("Campo de visão");
        float scale = coneTransform != null ? Mathf.Max(0.01f, coneTransform.lossyScale.x) : 1f;
        float localRange = viewDistance / scale;
        float halfAngle = viewAngle * 0.5f * Mathf.Deg2Rad;
        Vector3[] vertices = coneMesh.vertices;
        Vector3 origin = transform.position + transform.forward * apexOffset;

        for (int segment = 0; segment < segments; segment++)
        {
            float around = segment * Mathf.PI * 2f / segments;
            Vector3 localDirection = new Vector3(
                Mathf.Cos(around) * Mathf.Sin(halfAngle),
                Mathf.Sin(around) * Mathf.Sin(halfAngle),
                Mathf.Cos(halfAngle));
            Vector3 worldDirection = transform.TransformDirection(localDirection).normalized;
            float allowedDistance = viewDistance;
            Vector3 castOrigin = origin;
            float travelled = 0f;

            for (int hitCount = 0; hitCount < 4 && travelled < viewDistance; hitCount++)
            {
                if (!Physics.Raycast(castOrigin, worldDirection, out RaycastHit hit,
                        viewDistance - travelled, ~0, QueryTriggerInteraction.Ignore))
                    break;

                if (IsOwnCollider(hit.transform))
                {
                    float skip = hit.distance + 0.02f;
                    travelled += skip;
                    castOrigin += worldDirection * skip;
                    continue;
                }

                allowedDistance = travelled + hit.distance;
                break;
            }

            if (hasForbiddenViewBounds && forbiddenViewBounds.IntersectRay(
                    new Ray(origin, worldDirection), out float boundsEntry) &&
                boundsEntry >= 0f && boundsEntry < allowedDistance)
                allowedDistance = boundsEntry;

            float allowedLocalDistance = Mathf.Min(localRange, allowedDistance / scale);
            for (int ring = 0; ring < rings; ring++)
            {
                float fraction = (ring + 1f) / rings;
                int vertexIndex = 1 + ring * segments + segment;
                vertices[vertexIndex] = Vector3.forward * apexOffset +
                    localDirection * allowedLocalDistance * fraction;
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
}
