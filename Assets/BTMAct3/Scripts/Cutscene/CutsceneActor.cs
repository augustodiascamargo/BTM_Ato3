using UnityEngine;

/// <summary>
/// Personagem que atua em cutscene. Coloque no objeto raiz do personagem (o mesmo do Animator).
/// - Olhar: vira cabeça e pescoço para um alvo (trilha "Olhar"), com limites para não quebrar o pescoço.
/// - Falar: a boca mexe enquanto a legenda dele está na tela (campo "Quem fala" do clip de legenda).
///   Usa a forma "Falar" (blend shape) criada no menu "5. Importar personagens".
/// - Pegar objeto: estende o braço, pega e leva o objeto às duas mãos na altura de leitura (trilha
///   "Pegar objeto"). Um CutsceneProp (ex.: diário) abre quando o ator começa a ler.
/// - Andar: a trilha "Mover ator" move o personagem e liga a animação de andar pelo parâmetro "Speed".
/// Olhar e braços são feitos direto nos ossos depois da animação: o IK do Animator não roda quando a
/// Timeline controla o personagem.
/// </summary>
[DisallowMultipleComponent]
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
    Vector3 headForwardLocal, headUpLocal;
    bool headForwardReady;
    // Mãos dos modelos sem ossos de dedo (rig automático): giro de descanso (pulso reto) e a palma no espaço da mão.
    readonly Quaternion[] handRest = new Quaternion[2];
    readonly Vector3[] palmLocal = new Vector3[2];
    bool handsReady, noFingers;
    bool hasSpeed;

    // Fala
    SkinnedMeshRenderer mouthRenderer;
    int mouthIndex = -1;
    bool mouthSearched;
    float talkLevel, talkApplied;
    float talkSeed;
    MouthOpening opening;

    // Lugar no cenário (trilha "Mover ator"). A trilha de Animation da Timeline prende a raiz do Animator
    // no ponto inicial a cada quadro; por isso o lugar é reaplicado aqui, depois da animação.
    Vector3 placePosition;
    Quaternion placeRotation;
    bool hasPlace;

    // Pegar objeto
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

    // ------------------------------------------------------------------ API das trilhas
    /// <summary>Alvo para olhar (null = parar de olhar) e o quanto olhar (0 a 1).</summary>
    public void SetLook(Transform target, float weight)
    {
        if (target != null)
            lookTarget = target;
        lookWeight = target != null ? Mathf.Clamp01(weight) : 0f;
    }

    /// <summary>Põe o ator neste lugar (e mantém, mesmo com trilhas de Animation tocando nele).</summary>
    public void Place(Vector3 position, Quaternion rotation)
    {
        placePosition = position;
        placeRotation = rotation;
        hasPlace = true;
        transform.SetPositionAndRotation(position, rotation);
    }

    /// <summary>Parâmetro "Speed" do Animator (0 = parado; ~1 = andando).</summary>
    public void SetWalkSpeed(float speed)
    {
        walkSpeed = speed;
        if (hasSpeed && Animator != null && Animator.isActiveAndEnabled)
            Animator.SetFloat(SpeedHash, speed);
    }

    /// <summary>O quanto o ator está falando agora (0 = calado, 1 = falando).</summary>
    public void SetTalking(float level) => talkLevel = Mathf.Clamp01(level);

    /// <summary>
    /// Pegar objeto: fase 0 a 1 do gesto (0–0,4 alcança, 0,4 pega, 0,4–0,7 traz para ler, 0,7–1 lendo).
    /// Fase negativa = solta o gesto (o objeto continua na mão se já foi pego).
    /// </summary>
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
            // O objeto já está na mão (soltou o gesto antes): só traz de novo para a frente, sem alcançar.
            regrab = true;
            grabFrom = grabObject.position;
            grabFromRotation = grabObject.rotation;
        }
        grabPhase = phase;
    }

    /// <summary>Ponto para onde os outros olham: a cabeça, se for humanoide.</summary>
    public Vector3 HeadPosition
    {
        get
        {
            Animator a = Animator;
            Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position : transform.position + Vector3.up * 1.6f;
        }
    }

    // ------------------------------------------------------------------ por quadro
    void LateUpdate()
    {
        Animator a = Animator;
        if (a == null || !a.isHuman)
            return;
        float dt = Application.isPlaying ? Time.deltaTime : 1f;
        if (Application.isPlaying && hasPlace)
        {
            TurnTowardLook(dt);
            transform.SetPositionAndRotation(placePosition, placeRotation);
        }
        UpdateMouth(dt);
        if (Application.isPlaying)
            UpdateGrab(a);
        UpdateLook(a, dt);
    }

    float walkSpeed;
    bool turningToLook;

    /// <summary>
    /// Parado e olhando para alguém muito de lado (mais de 45°), o ator vira o corpo aos poucos para ele.
    /// Antes só a cabeça girava, até o limite de 70°, e os personagens conversavam olhando para o lado.
    /// </summary>
    void TurnTowardLook(float dt)
    {
        if (lookTarget == null || lookWeight < 0.5f || walkSpeed > 0.05f || (grabPhase >= 0f && !attached))
        {
            turningToLook = false;
            return;
        }
        CutsceneActor other = lookTarget.GetComponentInParent<CutsceneActor>();
        Vector3 point = other != null && other != this ? other.HeadPosition : lookTarget.position;
        Vector3 to = point - placePosition;
        to.y = 0f;
        if (to.sqrMagnitude < 0.04f)
            return;
        float yaw = Vector3.SignedAngle(placeRotation * Vector3.forward, to, Vector3.up);
        if (Mathf.Abs(yaw) > 45f) turningToLook = true;
        else if (Mathf.Abs(yaw) < 12f) turningToLook = false;
        if (!turningToLook)
            return;
        float step = Mathf.Sign(yaw) * Mathf.Min(Mathf.Abs(yaw), 150f * dt);
        placeRotation = Quaternion.AngleAxis(step, Vector3.up) * placeRotation;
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
        // Sílabas: abre e fecha num ritmo irregular, com pausas curtas.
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
            // Soltou o gesto: se já tinha pego, carrega o objeto na mão (refeito a cada quadro, depois da
            // animação). Antes ele era preso ao osso com a distância da pose de leitura e ficava "voando"
            // na frente do corpo quando o braço balançava ao andar.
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
        Vector3 forward = transform.forward, right = transform.right;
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
        // Pegando de novo: pula o alcance (a fase 0–1 vira 0,4–1).
        float phase = regrab ? Mathf.Lerp(0.4f, 1f, grabPhase) : grabPhase;

        if (phase < 0.4f)
        {
            // Estende o braço: a palma desce sobre a borda mais próxima do objeto (ou sobre o cabo).
            float w = Mathf.SmoothStep(0f, 1f, phase / 0.4f);
            Bounds local = LocalBounds(grabObject);
            Vector3 grip = handle != null ? RendererCenter(handle) : ClosestTopEdge(grabObject, local, hand.position);
            Vector3 reach = Vector3.ProjectOnPlane(grip - hand.position, Vector3.up);
            reach = reach.sqrMagnitude > 1e-6f ? reach.normalized : forward;
            Vector3 wrist = grip + Vector3.up * (0.035f * h / 1.6f) - reach * PalmLength(a, rightHand) * 0.8f;
            // O objeto ficava fora do alcance do braço (marca longe da mesa): a mão parava no ar e o objeto
            // "voava" até ela. Agora o ator dá um passo curto até o objeto e inclina o tronco para baixo.
            if (!regrab && w > 0f)
                StepAndLean(a, side, wrist, w);
            Curl(a, rightHand, 0.7f * w);
            // Palma para baixo: a linha indicador → mínimo aponta para o lado de fora da mão.
            ArmPose.Solve(a, side, wrist, sideDir * 0.3f - Vector3.up, sideDir, w);
            OrientHand(a, rightHand, Vector3.down, w);
            return;
        }

        bool justAttached = !attached;
        attached = true;
        reachStarted = false;
        float bring = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phase - 0.4f) / 0.3f));
        // O tronco volta a ficar reto enquanto traz o objeto.
        if (reachLean > 0.01f)
            Lean(a, reachLean * (1f - bring));
        Vector3 toFace = head.position - readPoint;
        Quaternion readRotation = Quaternion.LookRotation(-forward, Vector3.Lerp(Vector3.up, toFace.normalized, 0.6f));

        if (handle != null)
        {
            // Objeto com cabo (o espelho): uma mão só, cabo na palma, o vidro virado para o rosto.
            Vector3 wrist = Vector3.Lerp(grabFrom, readPoint + sideDir * (0.05f * h) - Vector3.up * (0.08f * h), bring);
            Curl(a, rightHand, 0.85f);
            ArmPose.Solve(a, side, wrist, sideDir * 0.4f - Vector3.up, Vector3.zero, 1f);
            OrientHand(a, rightHand, -sideDir, 1f);
            grabObject.rotation = Quaternion.Slerp(grabFromRotation, HandleRotation(grabObject, handle, head.position - wrist), bring);
            Vector3 palm = Palm(a, rightHand);
            Vector3 before = grabObject.position;
            grabObject.position += palm - RendererCenter(handle);
            // Se a mão não chegou a tocar o cabo, o objeto não salta até ela: a diferença some em ~0,25 s.
            if (justAttached) { attachOffset = before - grabObject.position; attachTime = Time.time; }
            float fade = 1f - Mathf.Clamp01((Time.time - attachTime) / 0.25f);
            if (fade > 0f) grabObject.position += attachOffset * Mathf.SmoothStep(0f, 1f, fade);
        }
        else
        {
            // Livro/caderno: o objeto vai para a frente do peito e as duas mãos seguram as laterais.
            grabObject.SetPositionAndRotation(Vector3.Lerp(grabFrom, readPoint, bring),
                Quaternion.Slerp(grabFromRotation, readRotation, bring));
            Bounds local = LocalBounds(grabObject);
            Vector3 axis = grabObject.TransformDirection(Vector3.right);
            Vector3 center = grabObject.TransformPoint(local.center);
            float half = local.extents.x * grabObject.lossyScale.x;
            Vector3 outward = Vector3.Dot(axis, sideDir) >= 0f ? axis : -axis;
            float palm = PalmLength(a, rightHand);
            // Pulso um pouco para fora e para baixo da borda: os dedos dobram por trás da capa.
            Vector3 mainWrist = center + outward * (half + palm * 0.12f) - Vector3.up * (0.03f * h) + forward * 0.015f;
            Vector3 otherWrist = center - outward * (half + palm * 0.12f) - Vector3.up * (0.03f * h) + forward * 0.015f;
            Curl(a, rightHand, 0.7f);
            Curl(a, !rightHand, 0.7f * bring);
            // Linha indicador → mínimo para baixo: polegar em cima, palmas viradas para as bordas do livro.
            // (Com Vector3.up a mão girava 180° no antebraço e ficava invertida, com o dorso no livro.)
            ArmPose.Solve(a, side, mainWrist, sideDir * 0.5f - Vector3.up, Vector3.down, 1f);
            ArmPose.Solve(a, other, otherWrist, -sideDir * 0.5f - Vector3.up, Vector3.down, bring);
            OrientHand(a, rightHand, -outward, 1f);   // palmas viradas para as bordas do livro
            OrientHand(a, !rightHand, outward, bring);
        }

        CutsceneProp prop = grabObject.GetComponent<CutsceneProp>();
        if (prop != null)
            prop.SetOpen(phase >= 0.7f);
        if (phase >= 0.6f)
            SetLook(grabObject, 1f);
    }

    // ------------------------------------------------------------------ mãos
    /// <summary>Objeto pendurado na mão, ao lado do corpo: cabo na palma (espelho) ou borda na mão (livro).</summary>
    void Carry(Animator a)
    {
        Transform hand = a.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform lower = a.GetBoneTransform(rightHand ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        if (hand == null || lower == null)
            return;
        Vector3 along = hand.position - lower.position;               // antebraço, do cotovelo para a mão
        along = along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.down;
        Vector3 sideDir = rightHand ? transform.right : -transform.right;
        Vector3 outward = Vector3.ProjectOnPlane(sideDir, along);
        outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : sideDir;
        // Palma: um pouco além do pulso, na linha do antebraço (os modelos sem ossos de dedo não têm outra referência).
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
            // Espelho: cabo na palma, vidro seguindo o antebraço para baixo, a face virada para a perna.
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
            // Livro/caderno: em pé ao lado da perna, a mão segurando a borda de cima, a capa para fora.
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

    /// <summary>
    /// Passo curto na direção do objeto (no máximo 45 cm) e tronco inclinado quando ele está baixo,
    /// para o pulso chegar ao ponto de pegar. Proporcional a <paramref name="w"/> (o gesto de alcançar).
    /// </summary>
    void StepAndLean(Animator a, ArmPose.Side side, Vector3 wrist, float w)
    {
        bool left = side == ArmPose.Side.Left;
        Transform upper = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform lower = a.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (upper == null || lower == null || hand == null)
            return;
        float arm = Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position);

        // Passo: o ombro fica a ~55% do braço (na horizontal) do ponto de pegar.
        Vector3 flat = Vector3.ProjectOnPlane(wrist - upper.position, Vector3.up);
        float extra = flat.magnitude - arm * 0.55f;
        if (extra > 0.01f && flat.sqrMagnitude > 1e-6f)
            reachStep = Vector3.ClampMagnitude(flat.normalized * extra, 0.45f);
        placePosition = reachBase + reachStep * w;
        transform.position = placePosition;

        // Tronco: inclina até 25° quando o objeto está mais baixo que o braço alcança de pé.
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
        Quaternion tilt = Quaternion.AngleAxis(degrees * 0.5f, transform.right);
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

    /// <summary>Giro do objeto com cabo: cabo para baixo, vidro (pDisc2, eixo Y) virado para o rosto.</summary>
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
        // Centro da malha pela transformação (Renderer.bounds pode estar atrasado dentro do mesmo quadro).
        MeshFilter mf = t.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? t.TransformPoint(mf.sharedMesh.bounds.center) : t.position;
    }

    /// <summary>Caixa do objeto no espaço dele (só as partes visíveis: livro aberto ou fechado).</summary>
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

    /// <summary>Ponto no meio da borda de cima mais perto da mão (onde a palma pousa para pegar).</summary>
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
        // Um pouco para dentro da borda, para os dedos ficarem em cima do objeto.
        return obj.TransformPoint(Vector3.Lerp(best, new Vector3(c.x, c.y + e.y, c.z), 0.2f));
    }

    static Vector3 Palm(Animator a, bool right)
    {
        Transform hand = a.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform middle = a.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        if (middle != null)
            return Vector3.Lerp(hand.position, middle.position, 0.6f);
        // Sem ossos de dedo: a palma fica um pouco além do pulso, seguindo o antebraço.
        Transform lower = a.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        if (lower == null)
            return hand.position;
        Vector3 along = hand.position - lower.position;
        return hand.position + along.normalized * (0.3f * along.magnitude);
    }

    /// <summary>
    /// Só para modelos sem ossos de dedo (o ArmPose não consegue endireitar a mão deles): pulso reto como no
    /// descanso e antebraço girado no próprio eixo para a palma apontar para "palmToward".
    /// </summary>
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

    /// <summary>Guarda o giro de descanso das mãos (o prefab está em pose T, palmas para baixo).</summary>
    void CaptureHands(Animator a)
    {
        if (a == null || !a.isHuman)
            return;
        noFingers = a.GetBoneTransform(HumanBodyBones.RightIndexProximal) == null;
        // Direção do rosto medida na pose T (o rosto aponta exatamente para a frente do corpo). Antes era
        // medida na 1ª vez que o ator olhava, já no meio da animação: se a cabeça estivesse inclinada naquele
        // quadro, o erro ficava para a cutscene inteira (rosto torto).
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        if (head != null)
        {
            headForwardLocal = Quaternion.Inverse(head.rotation) * transform.forward;
            headUpLocal = Quaternion.Inverse(head.rotation) * transform.up;
            headForwardReady = true;
        }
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

    /// <summary>
    /// Fecha os dedos (0 = solto, 1 = punho) girando os ossos dos dedos na direção da palma.
    /// A palma é achada pela geometria da mão (linha dos nós dos dedos × direção dos dedos), então vale para qualquer rig.
    /// Chame antes do ArmPose.Solve (os dedos são filhos da mão e acompanham o giro do braço).
    /// </summary>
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
        for (int finger = 0; finger < 4; finger++) // indicador, médio, anelar, mínimo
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
        // Polegar: só fecha um pouco por cima dos dedos.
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

    /// <summary>Giro (no mundo) que leva o rosto a olhar para "wanted" com o topo da cabeça para cima.</summary>
    Quaternion Upright(Transform head, Vector3 wanted)
    {
        Vector3 face = head.rotation * headForwardLocal;
        Vector3 up = head.rotation * headUpLocal;
        if (wanted.sqrMagnitude < 1e-6f || face.sqrMagnitude < 1e-6f || Vector3.Cross(wanted, Vector3.up).sqrMagnitude < 1e-6f)
            return Quaternion.identity;
        return Quaternion.LookRotation(wanted, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(face, up));
    }

    void UpdateLook(Animator a, float dt)
    {
        appliedWeight = Mathf.MoveTowards(appliedWeight, lookWeight, blendSpeed * dt);
        if (appliedWeight <= 0.001f || lookTarget == null)
            return;
        Transform head = a.GetBoneTransform(HumanBodyBones.Head);
        Transform neck = a.GetBoneTransform(HumanBodyBones.Neck);
        if (head == null)
            return;
        if (!headForwardReady)
        {
            // Para onde o rosto aponta, no espaço do osso da cabeça (o corpo está de frente na 1ª vez).
            headForwardLocal = Quaternion.Inverse(head.rotation) * transform.forward;
            headUpLocal = Quaternion.Inverse(head.rotation) * transform.up;
            headForwardReady = true;
        }

        CutsceneActor other = lookTarget.GetComponentInParent<CutsceneActor>();
        Vector3 point = other != null && other != this ? other.HeadPosition : lookTarget.position;
        Vector3 wanted = Clamp(point - head.position);

        // Gira mantendo o rosto em pé (o "para cima" da cabeça fica no plano vertical): o giro mínimo
        // (FromToRotation) inclinava a cabeça de lado e os personagens ficavam tortos ao olhar para alguém.
        if (neck != null && neckShare > 0f)
            neck.rotation = Quaternion.Slerp(Quaternion.identity, Upright(head, wanted), neckShare * appliedWeight) * neck.rotation;
        head.rotation = Quaternion.Slerp(Quaternion.identity, Upright(head, wanted), appliedWeight) * head.rotation;
    }

    /// <summary>Limita o olhar em relação ao corpo (giro para os lados e para cima/baixo).</summary>
    Vector3 Clamp(Vector3 direction)
    {
        Vector3 local = transform.InverseTransformDirection(direction.normalized);
        float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        float flat = new Vector2(local.x, local.z).magnitude;
        float pitch = Mathf.Atan2(local.y, flat) * Mathf.Rad2Deg;
        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        return transform.TransformDirection(Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward);
    }
}
