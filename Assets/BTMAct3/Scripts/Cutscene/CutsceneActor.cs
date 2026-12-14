using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public sealed class CutsceneActor : MonoBehaviour
{
    [SerializeField] Animator animator;
    [Header("Olhar")]
    [SerializeField, Range(0f, 90f)] float maxYaw = 70f;
    [SerializeField, Range(0f, 60f)] float maxPitch = 30f;
    [Tooltip("Quanto do giro vai para o pescoço (o resto vai para a cabeça).")]
    [SerializeField, Range(0f, 1f)] float neckShare = 0.35f;
    [Tooltip("Velocidade para começar/parar de olhar.")]
    [SerializeField] float blendSpeed = 4f;

    [Header("Falar")]
    [Tooltip("Abertura máxima da boca (0 a 100) enquanto fala.")]
    [SerializeField, Range(0f, 100f)] float mouthOpen = 85f;
    [Tooltip("Sílabas por segundo (mais alto = boca mais rápida).")]
    [SerializeField] float syllables = 9f;

    [Header("Pegar objeto")]
    [Tooltip("Mão que pega o objeto.")]
    [SerializeField] bool rightHand = true;
    [Tooltip("Onde o objeto fica para ler: frente do peito (fração da altura) e um pouco acima.")]
    [SerializeField] float readForward = 0.2f;
    [SerializeField] float readUp = 0.05f;

    public const string MouthShape = "Falar";
    public const string MouthOpening = "Boca_Abertura";
    static readonly int SpeedHash = Animator.StringToHash("Speed");

    Transform lookTarget;
    float lookWeight, appliedWeight;
    readonly Quaternion[] handRest = new Quaternion[2];
    readonly Vector3[] palmLocal = new Vector3[2];
    bool handsReady, noFingers;
    bool hasSpeed;

    SkinnedMeshRenderer mouthRenderer;
    int mouthIndex = -1;
    bool mouthSearched;
    float talkLevel, talkApplied;
    float talkSeed;
    MouthOpening opening;

    Vector3 placePosition;
    Quaternion placeRotation;
    Quaternion homeRotation;
    float bodyYaw;
    bool hasPlace;
    float facingTarget, facingApplied;
    bool facingLogged;
    bool cameraFocus, cameraCut, hasCameraPosition;
    Vector3 cameraPoint, lastCameraPosition, lastLookPoint;
    const float MaxCameraBodyYaw = 60f;
    string focusReason = "";
    float lookYaw;
    float reportAt = -1f;
    bool checkOverwrite, overwriteLogged, reportArmed;
    Quaternion lastRootRotation, lastHeadLocal;
    static int reports;
    static int cameraFrame = -1;
    static Camera frameCamera;
    static UnityEngine.Playables.PlayableDirector sceneDirector;

    Transform grabObject;
    float grabPhase = -1f;
    bool attached;
    Vector3 grabFrom;

    public Animator Animator
    {
        get
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            return animator;
        }
    }

    void Awake()
    {
        Animator a = Animator;
        if (a != null && a.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in a.parameters)
                if (p.nameHash == SpeedHash && p.type == AnimatorControllerParameterType.Float)
                    hasSpeed = true;
        talkSeed = Random.value * 10f;
        Place(transform.position, transform.rotation);
        CaptureHands(a);
    }

    public void SetLook(Transform target, float weight)
    {
        if (target != null)
            lookTarget = target;
        lookWeight = target != null ? Mathf.Clamp01(weight) : 0f;
    }

    public void Place(Vector3 position, Quaternion rotation)
    {
        placePosition = position;
        homeRotation = rotation;
        placeRotation = Quaternion.AngleAxis(bodyYaw, Vector3.up) * rotation;
        hasPlace = true;
        transform.SetPositionAndRotation(position, Quaternion.AngleAxis(-facingApplied, Vector3.up) * placeRotation);
    }

    public void SetWalkSpeed(float speed)
    {
        walkSpeed = speed;
        if (hasSpeed && Animator != null && Animator.isActiveAndEnabled)
            Animator.SetFloat(SpeedHash, speed);
    }

    public void SetTalking(float level) => talkLevel = Mathf.Clamp01(level);

    public void SetGrab(Transform target, float phase)
    {
        if (target != null && target != grabObject)
        {
            grabObject = target;
            attached = false;
            regrab = false;
            reachStarted = false;
        }
        else if (attached && grabPhase < 0f && phase >= 0f)
        {
            regrab = true;
            grabFrom = grabObject.position;
            grabFromRotation = grabObject.rotation;
        }
        grabPhase = phase;
    }

    public Vector3 HeadPosition
    {
        get
        {
            Animator a = Animator;
            Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position : transform.position + Vector3.up * 1.6f;
        }
    }

    void LateUpdate()
    {
        Animator a = Animator;
        if (a == null || !a.isHuman)
            return;
        float dt = Application.isPlaying ? Time.deltaTime : 1f;
        UpdateCameraFocus();
        if (Application.isPlaying && hasPlace)
        {
            TurnTowardLook(dt);
            transform.SetPositionAndRotation(placePosition, placeRotation);
            CorrectFacing(a, dt);
        }
        UpdateMouth(dt);
        if (Application.isPlaying)
            UpdateGrab(a);
        UpdateLook(a, dt);
        if (Application.isPlaying)
            Report(a);
    }

    void Update()
    {
        if (!checkOverwrite || overwriteLogged || !Application.isPlaying)
            return;
        Animator a = Animator;
        Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        float root = Quaternion.Angle(transform.rotation, lastRootRotation);
        float headAngle = head != null ? Quaternion.Angle(head.localRotation, lastHeadLocal) : 0f;
        if (root > 1f || headAngle > 1f)
        {
            overwriteLogged = true;
            Debug.Log("[Cutscene] " + name + ": algo mudou a raiz (" + root.ToString("0") + "°) ou a cabeça (" + headAngle.ToString("0") + "°) depois do LateUpdate.");
        }
    }

    void Report(Animator a)
    {
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        lastRootRotation = transform.rotation;
        lastHeadLocal = head != null ? head.localRotation : Quaternion.identity;
        checkOverwrite = true;
        if (cameraCut || !reportArmed)
        {
            reportArmed = true;
            reportAt = Time.time + 0.5f;
        }
        if (reportAt < 0f || Time.time < reportAt || reports >= 160)
            return;
        reportAt = -1f;
        reports++;
        if (sceneDirector == null)
            sceneDirector = FindAnyObjectByType<UnityEngine.Playables.PlayableDirector>();
        Camera cam = ViewCamera();
        Vector3 body = RawBodyForward(a);
        Vector3 toCamera = cam != null ? cam.transform.position - transform.position : Vector3.zero;
        Debug.Log("[Cutscene] t=" + (sceneDirector != null ? sceneDirector.time : 0).ToString("0.0") + " " + name +
            ": marca " + Yaw(homeRotation * Vector3.forward).ToString("0") + "°, raiz " + Yaw(transform.forward).ToString("0") +
            "°, corpo " + Yaw(body).ToString("0") + "°, giro " + bodyYaw.ToString("0") + "°, correção " + facingApplied.ToString("0") +
            "°, olhar " + lookYaw.ToString("0") + "°, câmera " + (cam != null ? cam.name : "nenhuma") + " em " + Yaw(toCamera).ToString("0") +
            "°, foco " + (cameraFocus ? "sim" : "não (" + focusReason + ")") + ", animator " + a.name + ".");
    }

    static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    Camera ViewCamera()
    {
        if (cameraFrame == Time.frameCount && frameCamera != null)
            return frameCamera;
        cameraFrame = Time.frameCount;
        Camera main = Camera.main;
        frameCamera = null;
        if (main != null && main.isActiveAndEnabled && main.targetTexture == null && main.gameObject.scene == gameObject.scene)
            frameCamera = main;
        else
            foreach (Camera c in Camera.allCameras)
                if (c.targetTexture == null && c.gameObject.scene == gameObject.scene && (frameCamera == null || c.depth > frameCamera.depth))
                    frameCamera = c;
        if (frameCamera == null)
            frameCamera = main;
        return frameCamera;
    }

    float walkSpeed;
    const float MaxBodyYaw = 30f;

    void UpdateCameraFocus()
    {
        cameraFocus = false;
        cameraCut = false;
        Camera cam = Application.isPlaying ? ViewCamera() : null;
        if (cam == null || !cam.isActiveAndEnabled)
        {
            focusReason = "sem câmera";
            hasCameraPosition = false;
            return;
        }
        Vector3 position = cam.transform.position;
        cameraCut = hasCameraPosition && (position - lastCameraPosition).sqrMagnitude > 0.36f;
        lastCameraPosition = position;
        hasCameraPosition = true;
        if (walkSpeed > 0.05f || grabPhase >= 0f || attached)
        {
            focusReason = walkSpeed > 0.05f ? "andando" : "segurando objeto";
            return;
        }
        if (lookTarget != null && lookWeight > 0.05f)
        {
            focusReason = "olhando " + lookTarget.name;
            return;
        }
        Animator a = Animator;
        Transform hips = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Hips) : null;
        Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        if (hips == null || head == null || Vector3.Dot(head.position - hips.position, Vector3.up) < 0.35f)
        {
            focusReason = "não está de pé";
            return;
        }
        Vector3 view = cam.WorldToViewportPoint(HeadPosition);
        if (view.z < 1.8f)
        {
            focusReason = "perto da câmera";
            return;
        }
        if (view.x < -0.05f || view.x > 1.05f || view.y < -0.1f || view.y > 1.15f)
        {
            focusReason = "fora do quadro";
            return;
        }
        focusReason = "";
        cameraFocus = true;
        cameraPoint = position;
    }

    void TurnTowardLook(float dt)
    {
        float wanted = 0f;
        float limit = MaxBodyYaw;
        bool hasPoint = false;
        Vector3 point = Vector3.zero;
        if (cameraFocus)
        {
            point = cameraPoint;
            limit = MaxCameraBodyYaw;
            hasPoint = true;
        }
        else if (lookTarget != null && lookWeight >= 0.5f && walkSpeed <= 0.05f && (grabPhase < 0f || attached))
        {
            CutsceneActor other = lookTarget.GetComponentInParent<CutsceneActor>();
            point = other != null && other != this ? other.HeadPosition : lookTarget.position;
            hasPoint = true;
        }
        if (hasPoint)
        {
            Vector3 to = point - placePosition;
            to.y = 0f;
            if (to.sqrMagnitude >= 0.04f)
            {
                float yaw = Vector3.SignedAngle(homeRotation * Vector3.forward, to, Vector3.up);
                if (Mathf.Abs(yaw) > 150f && Mathf.Abs(bodyYaw) > 1f) yaw = Mathf.Sign(bodyYaw) * Mathf.Abs(yaw);
                float excess = Mathf.Abs(yaw) - Mathf.Min(maxYaw, 55f);
                if (excess > 0f) wanted = Mathf.Sign(yaw) * Mathf.Min(excess + 8f, limit);
            }
        }
        bodyYaw = cameraCut ? wanted : Mathf.MoveTowards(bodyYaw, wanted, 45f * dt);
        placeRotation = Quaternion.AngleAxis(bodyYaw, Vector3.up) * homeRotation;
    }

    void UpdateMouth(float dt)
    {
        if (!mouthSearched)
        {
            mouthSearched = true;
            opening = GetComponentInChildren<MouthOpening>(true);
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int i = r.sharedMesh != null ? r.sharedMesh.GetBlendShapeIndex(MouthShape) : -1;
                if (i >= 0) { mouthRenderer = r; mouthIndex = i; break; }
            }
        }
        if (mouthRenderer == null && opening == null)
            return;
        talkApplied = Mathf.MoveTowards(talkApplied, talkLevel, 6f * dt);
        float t = (Application.isPlaying ? Time.time : (float)UnityEditor_Time()) + talkSeed;
        float syl = Mathf.Abs(Mathf.Sin(t * syllables * 0.5f * Mathf.PI)) * (0.55f + 0.45f * Mathf.Sin(t * 2.3f + 1.7f));
        float open01 = talkApplied * Mathf.Clamp01(syl) * (mouthOpen / 100f);
        if (mouthRenderer != null)
            mouthRenderer.SetBlendShapeWeight(mouthIndex, open01 * 100f);
        if (opening != null)
            opening.SetOpen(open01);
    }

    static double UnityEditor_Time() => Time.realtimeSinceStartupAsDouble;

    void UpdateGrab(Animator a)
    {
        if (grabObject == null)
            return;
        if (grabPhase < 0f)
        {
            if (attached)
                Carry(a);
            return;
        }
        Transform hand = a.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        Transform foot = a.GetBoneTransform(HumanBodyBones.LeftFoot);
        if (hand == null || head == null || foot == null)
            return;
        float h = Mathf.Max(0.5f, head.position.y - foot.position.y);
        Vector3 forward = Facing * Vector3.forward, right = Facing * Vector3.right;
        Vector3 chest = Vector3.Lerp(foot.position, head.position, 0.78f);
        Vector3 readPoint = chest + forward * (readForward * h) + Vector3.up * (readUp * h);
        ArmPose.Side side = rightHand ? ArmPose.Side.Right : ArmPose.Side.Left;
        ArmPose.Side other = rightHand ? ArmPose.Side.Left : ArmPose.Side.Right;
        Vector3 sideDir = rightHand ? right : -right;
        if (handleOf != grabObject)
        {
            handleOf = grabObject;
            cachedHandle = FindHandle(grabObject);
        }
        Transform handle = cachedHandle;

        if (!attached && grabPhase < 0.4f)
        {
            grabFrom = grabObject.position;
            grabFromRotation = grabObject.rotation;
            if (!reachStarted)
            {
                reachStarted = true;
                reachBase = placePosition;
                reachStep = Vector3.zero;
                reachLean = 0f;
            }
        }
        float phase = regrab ? Mathf.Lerp(0.4f, 1f, grabPhase) : grabPhase;

        if (phase < 0.4f)
        {
            float w = Mathf.SmoothStep(0f, 1f, phase / 0.4f);
            Bounds local = LocalBounds(grabObject);
            Vector3 grip = handle != null ? RendererCenter(handle) : ClosestTopEdge(grabObject, local, hand.position);
            Vector3 reach = Vector3.ProjectOnPlane(grip - hand.position, Vector3.up);
            reach = reach.sqrMagnitude > 1e-6f ? reach.normalized : forward;
            Vector3 wrist = grip + Vector3.up * (0.035f * h / 1.6f) - reach * PalmLength(a, rightHand) * 0.8f;
            if (!regrab && w > 0f)
                StepAndLean(a, side, wrist, w);
            Curl(a, rightHand, 0.7f * w);
            ArmPose.Solve(a, side, wrist, sideDir * 0.3f - Vector3.up, sideDir, w);
            OrientHand(a, rightHand, Vector3.down, w);
            return;
        }

        bool justAttached = !attached;
        attached = true;
        reachStarted = false;
        float bring = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phase - 0.4f) / 0.3f));
        if (reachLean > 0.01f)
            Lean(a, reachLean * (1f - bring));
        Vector3 toFace = head.position - readPoint;
        Quaternion readRotation = Quaternion.LookRotation(-forward, Vector3.Lerp(Vector3.up, toFace.normalized, 0.6f));

        if (handle != null)
        {
            Vector3 wrist = Vector3.Lerp(grabFrom, readPoint + sideDir * (0.05f * h) - Vector3.up * (0.08f * h), bring);
            Curl(a, rightHand, 0.85f);
            ArmPose.Solve(a, side, wrist, sideDir * 0.4f - Vector3.up, Vector3.zero, 1f);
            OrientHand(a, rightHand, -sideDir, 1f);
            grabObject.rotation = Quaternion.Slerp(grabFromRotation, HandleRotation(grabObject, handle, head.position - wrist), bring);
            Vector3 palm = Palm(a, rightHand);
            Vector3 before = grabObject.position;
            grabObject.position += palm - RendererCenter(handle);
            if (justAttached) { attachOffset = before - grabObject.position; attachTime = Time.time; }
            float fade = 1f - Mathf.Clamp01((Time.time - attachTime) / 0.25f);
            if (fade > 0f) grabObject.position += attachOffset * Mathf.SmoothStep(0f, 1f, fade);
        }
        else
        {
            grabObject.SetPositionAndRotation(Vector3.Lerp(grabFrom, readPoint, bring),
                Quaternion.Slerp(grabFromRotation, readRotation, bring));
            Bounds local = LocalBounds(grabObject);
            Vector3 axis = grabObject.TransformDirection(Vector3.right);
            Vector3 center = grabObject.TransformPoint(local.center);
            float half = local.extents.x * grabObject.lossyScale.x;
            Vector3 outward = Vector3.Dot(axis, sideDir) >= 0f ? axis : -axis;
            float palm = PalmLength(a, rightHand);
            Vector3 mainWrist = center + outward * (half + palm * 0.12f) - Vector3.up * (0.03f * h) + forward * 0.015f;
            Vector3 otherWrist = center - outward * (half + palm * 0.12f) - Vector3.up * (0.03f * h) + forward * 0.015f;
            Curl(a, rightHand, 0.7f);
            Curl(a, !rightHand, 0.7f * bring);
            ArmPose.Solve(a, side, mainWrist, sideDir * 0.5f - Vector3.up, Vector3.down, 1f);
            ArmPose.Solve(a, other, otherWrist, -sideDir * 0.5f - Vector3.up, Vector3.down, bring);
            OrientHand(a, rightHand, -outward, 1f);
            OrientHand(a, !rightHand, outward, bring);
        }

        CutsceneProp prop = grabObject.GetComponent<CutsceneProp>();
        if (prop != null)
            prop.SetOpen(phase >= 0.7f);
        if (phase >= 0.6f)
            SetLook(grabObject, 1f);
    }

    void Carry(Animator a)
    {
        Transform hand = a.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform lower = a.GetBoneTransform(rightHand ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        if (hand == null || lower == null)
            return;
        Vector3 along = hand.position - lower.position;
        along = along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.down;
        Vector3 sideDir = rightHand ? Facing * Vector3.right : Facing * Vector3.left;
        Vector3 outward = Vector3.ProjectOnPlane(sideDir, along);
        outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : sideDir;
        Vector3 palm = Palm(a, rightHand);
        if ((palm - hand.position).sqrMagnitude < 1e-6f)
            palm = hand.position + along * (0.35f * PalmLength(a, rightHand));
        Curl(a, rightHand, 0.85f);
        OrientHand(a, rightHand, -sideDir, 1f);
        palm = Palm(a, rightHand);

        if (handleOf != grabObject)
        {
            handleOf = grabObject;
            cachedHandle = FindHandle(grabObject);
        }
        Transform handle = cachedHandle;
        if (handle != null)
        {
            Transform glass = null;
            foreach (Transform t in grabObject.GetComponentsInChildren<Transform>())
                if (t.name.EndsWith("pDisc2")) { glass = t; break; }
            Vector3 up = (glass != null ? RendererCenter(glass) : grabObject.position) - RendererCenter(handle);
            Vector3 normal = glass != null ? glass.up : grabObject.forward;
            if (up.sqrMagnitude > 1e-6f)
            {
                Quaternion current = Quaternion.LookRotation(normal, up);
                Quaternion wanted = Quaternion.LookRotation(-outward, along);
                grabObject.rotation = wanted * Quaternion.Inverse(current) * grabObject.rotation;
            }
            grabObject.position += palm - RendererCenter(handle);
        }
        else
        {
            Bounds local = LocalBounds(grabObject);
            grabObject.rotation = Quaternion.LookRotation(along, outward);
            Vector3 top = grabObject.TransformPoint(new Vector3(local.center.x, local.center.y, local.min.z));
            grabObject.position += palm + outward * 0.01f - top;
        }
    }

    bool regrab;
    bool reachStarted;
    Vector3 reachBase, reachStep;
    float reachLean;
    Vector3 attachOffset;
    float attachTime;
    Transform handleOf, cachedHandle;

    void StepAndLean(Animator a, ArmPose.Side side, Vector3 wrist, float w)
    {
        bool left = side == ArmPose.Side.Left;
        Transform upper = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform lower = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (upper == null || lower == null || hand == null)
            return;
        float arm = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position);

        Vector3 flat = Vector3.ProjectOnPlane(wrist - upper.position, Vector3.up);
        float extra = flat.magnitude - arm * 0.55f;
        if (extra > 0.01f && flat.sqrMagnitude > 1e-6f)
            reachStep = Vector3.ClampMagnitude(flat.normalized * extra, 0.45f);
        placePosition = reachBase + reachStep * w;
        transform.position = placePosition;

        float drop = upper.position.y - wrist.y;
        reachLean = Mathf.Max(reachLean, 25f * Mathf.Clamp01((drop - arm * 0.75f) / (arm * 0.5f)));
        Lean(a, reachLean * w);
    }

    void Lean(Animator a, float degrees)
    {
        if (degrees <= 0.01f)
            return;
        Transform spine = a.GetBoneTransform(HumanBodyBones.Spine);
        Transform chest = a.GetBoneTransform(HumanBodyBones.Chest);
        Quaternion tilt = Quaternion.AngleAxis(degrees * 0.5f, Facing * Vector3.right);
        if (spine != null) spine.rotation = tilt * spine.rotation;
        if (chest != null) chest.rotation = tilt * chest.rotation;
        else if (spine != null) spine.rotation = tilt * spine.rotation;
    }
    Quaternion grabFromRotation;

    static Transform FindHandle(Transform obj)
    {
        foreach (Transform t in obj.GetComponentsInChildren<Transform>())
            if (t.name.EndsWith("pCylinder4") || t.name.StartsWith("Cabo"))
                return t;
        return null;
    }

    static Quaternion HandleRotation(Transform obj, Transform handle, Vector3 toFace)
    {
        Transform glass = null;
        foreach (Transform t in obj.GetComponentsInChildren<Transform>())
            if (t.name.EndsWith("pDisc2")) { glass = t; break; }
        Vector3 normal = glass != null ? glass.up : obj.forward;
        Vector3 up = (glass != null ? RendererCenter(glass) : obj.position) - RendererCenter(handle);
        if (up.sqrMagnitude < 1e-6f || toFace.sqrMagnitude < 1e-6f)
            return obj.rotation;
        Quaternion current = Quaternion.LookRotation(normal, up);
        Quaternion wanted = Quaternion.LookRotation(toFace.normalized, Vector3.up);
        return wanted * Quaternion.Inverse(current) * obj.rotation;
    }

    static Vector3 RendererCenter(Transform t)
    {
        MeshFilter mf = t.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? t.TransformPoint(mf.sharedMesh.bounds.center) : t.position;
    }

    static Bounds LocalBounds(Transform obj)
    {
        bool any = false;
        Bounds b = new Bounds();
        foreach (MeshFilter mf in obj.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            Bounds m = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = obj.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return any ? b : new Bounds(Vector3.zero, Vector3.one * 0.1f);
    }

    static Vector3 ClosestTopEdge(Transform obj, Bounds local, Vector3 from)
    {
        Vector3 f = obj.InverseTransformPoint(from);
        Vector3 c = local.center, e = local.extents;
        Vector3[] edges =
        {
            new Vector3(c.x + e.x, c.y + e.y, c.z), new Vector3(c.x - e.x, c.y + e.y, c.z),
            new Vector3(c.x, c.y + e.y, c.z + e.z), new Vector3(c.x, c.y + e.y, c.z - e.z),
        };
        Vector3 best = edges[0];
        foreach (Vector3 p in edges)
            if ((p - f).sqrMagnitude < (best - f).sqrMagnitude) best = p;
        return obj.TransformPoint(Vector3.Lerp(best, new Vector3(c.x, c.y + e.y, c.z), 0.2f));
    }

    static Vector3 Palm(Animator a, bool right)
    {
        Transform hand = a.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform middle = a.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        if (middle != null)
            return Vector3.Lerp(hand.position, middle.position, 0.6f);
        Transform lower = a.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        if (lower == null)
            return hand.position;
        Vector3 along = hand.position - lower.position;
        return hand.position + along.normalized * (0.3f * along.magnitude);
    }

    void OrientHand(Animator a, bool right, Vector3 palmToward, float weight)
    {
        if (!handsReady || !noFingers || weight <= 0.001f)
            return;
        int i = right ? 1 : 0;
        Transform hand = a.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform lower = a.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        if (hand == null || lower == null)
            return;
        hand.localRotation = Quaternion.Slerp(hand.localRotation, handRest[i], weight);
        Vector3 forearm = hand.position - lower.position;
        if (forearm.sqrMagnitude < 1e-6f || palmToward.sqrMagnitude < 1e-6f)
            return;
        forearm.Normalize();
        Vector3 from = Vector3.ProjectOnPlane(hand.rotation * palmLocal[i], forearm);
        Vector3 to = Vector3.ProjectOnPlane(palmToward, forearm);
        if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f)
            return;
        lower.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(from, to, forearm) * weight, forearm) * lower.rotation;
    }

    void CaptureHands(Animator a)
    {
        if (a == null || !a.isHuman)
            return;
        noFingers = a.GetBoneTransform(HumanBodyBones.RightIndexProximal) == null;
        for (int i = 0; i < 2; i++)
        {
            Transform hand = a.GetBoneTransform(i == 1 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            if (hand == null)
                return;
            handRest[i] = hand.localRotation;
            palmLocal[i] = Quaternion.Inverse(hand.rotation) * -transform.up;
        }
        handsReady = true;
    }

    static float PalmLength(Animator a, bool right)
    {
        Transform hand = a.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform middle = a.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        return hand != null && middle != null ? Vector3.Distance(hand.position, middle.position) : 0.09f;
    }

    static void Curl(Animator a, bool right, float amount)
    {
        amount = Mathf.Clamp01(amount);
        if (amount <= 0.01f)
            return;
        Transform hand = a.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform index = a.GetBoneTransform(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
        Transform little = a.GetBoneTransform(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
        Transform middle = a.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        if (hand == null || index == null || little == null || middle == null)
            return;
        Vector3 palm = Vector3.Cross(index.position - little.position, middle.position - hand.position);
        if (right) palm = -palm;
        if (palm.sqrMagnitude < 1e-8f)
            return;
        palm.Normalize();

        HumanBodyBones first = right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal;
        for (int finger = 0; finger < 4; finger++)
        {
            Transform previous = hand;
            for (int joint = 0; joint < 3; joint++)
            {
                Transform bone = a.GetBoneTransform(first + finger * 3 + joint);
                if (bone == null) break;
                Transform next = joint < 2 ? a.GetBoneTransform(first + finger * 3 + joint + 1) : (bone.childCount > 0 ? bone.GetChild(0) : null);
                Vector3 dir = next != null ? next.position - bone.position : bone.position - previous.position;
                Vector3 axis = Vector3.Cross(dir, palm);
                if (axis.sqrMagnitude > 1e-10f)
                    bone.rotation = Quaternion.AngleAxis(FingerAngles[joint] * amount, axis.normalized) * bone.rotation;
                previous = bone;
            }
        }
        HumanBodyBones thumb = right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal;
        for (int joint = 0; joint < 2; joint++)
        {
            Transform bone = a.GetBoneTransform(thumb + joint);
            Transform next = a.GetBoneTransform(thumb + joint + 1);
            if (bone == null || next == null) break;
            Vector3 axis = Vector3.Cross(next.position - bone.position, palm);
            if (axis.sqrMagnitude > 1e-10f)
                bone.rotation = Quaternion.AngleAxis(22f * amount, axis.normalized) * bone.rotation;
        }
    }

    static readonly float[] FingerAngles = { 55f, 70f, 45f };

    Quaternion Facing => hasPlace && Application.isPlaying ? placeRotation : transform.rotation;

    void CorrectFacing(Animator a, float dt)
    {
        Transform hips = a.GetBoneTransform(HumanBodyBones.Hips);
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        if (hips != null && head != null && Vector3.Dot(head.position - hips.position, Vector3.up) > 0.25f)
        {
            Vector3 visual = RawBodyForward(a);
            if (visual.sqrMagnitude > 0.5f)
            {
                Vector3 root = transform.forward;
                root.y = 0f;
                float measured = Vector3.SignedAngle(root, visual, Vector3.up);
                if (Mathf.Abs(measured) > 30f)
                    facingTarget = measured;
                else if (Mathf.Abs(measured) < 20f)
                    facingTarget = 0f;
            }
        }
        if (Mathf.Abs(Mathf.DeltaAngle(facingApplied, facingTarget)) > 60f)
            facingApplied = facingTarget;
        else
            facingApplied = Mathf.MoveTowardsAngle(facingApplied, facingTarget, 360f * dt);
        if (Mathf.Abs(facingApplied) < 0.01f)
            return;
        if (!facingLogged && Mathf.Abs(facingTarget) > 30f)
        {
            facingLogged = true;
            Debug.Log("[Cutscene] " + name + " estava virado " + facingTarget.ToString("0") + "° em relação à marca; corrigido.");
        }
        transform.rotation = Quaternion.AngleAxis(-facingApplied, Vector3.up) * placeRotation;
    }

    Vector3 RawBodyForward(Animator a)
    {
        Transform la = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform ra = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform ll = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform rl = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Vector3 right = Vector3.zero;
        if (la != null && ra != null) right += (ra.position - la.position).normalized;
        if (ll != null && rl != null) right += (rl.position - ll.position).normalized;
        right.y = 0f;
        if (right.sqrMagnitude < 0.25f)
            return Vector3.zero;
        Vector3 forward = Vector3.Cross(right.normalized, Vector3.up);
        forward.y = 0f;
        return forward.normalized;
    }

    Vector3 BodyForward(Animator a)
    {
        Transform la = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform ra = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        Transform ll = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform rl = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Vector3 right = Vector3.zero;
        if (la != null && ra != null) right += (ra.position - la.position).normalized * 2f;
        if (ll != null && rl != null) right += (rl.position - ll.position).normalized;
        right.y = 0f;
        Vector3 forward = right.sqrMagnitude > 1e-4f ? Vector3.Cross(right.normalized, Vector3.up) : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 1e-4f)
            forward = Vector3.forward;
        return forward.normalized;
    }

    void UpdateLook(Animator a, float dt)
    {
        float weight = cameraFocus ? 1f : lookWeight;
        appliedWeight = cameraCut ? weight : Mathf.MoveTowards(appliedWeight, weight, blendSpeed * dt);
        if (appliedWeight <= 0.001f)
            return;
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        Transform neck = a.GetBoneTransform(HumanBodyBones.Neck);
        if (head == null)
            return;

        Vector3 point;
        if (cameraFocus)
            point = cameraPoint;
        else if (lookTarget != null && lookWeight > 0f)
        {
            CutsceneActor other = lookTarget.GetComponentInParent<CutsceneActor>();
            point = other != null && other != this ? other.HeadPosition : lookTarget.position;
        }
        else
            point = lastLookPoint;
        lastLookPoint = point;
        Vector3 direction = point - head.position;
        if (direction.sqrMagnitude < 1e-4f)
            return;
        Quaternion body = Quaternion.LookRotation(BodyForward(a), Vector3.up);
        Vector3 local = Quaternion.Inverse(body) * direction.normalized;
        float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
        lookYaw = yaw * appliedWeight;
        float pitch = Mathf.Clamp(Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -maxPitch, maxPitch);
        Quaternion turn = body * Quaternion.Euler(-pitch, yaw, 0f) * Quaternion.Inverse(body);

        Quaternion headRotation = head.rotation;
        if (neck != null && neckShare > 0f)
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, neckShare * appliedWeight) * neck.rotation;
        head.rotation = Quaternion.Slerp(Quaternion.identity, turn, appliedWeight) * headRotation;
    }
}
