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
    Vector3 headForwardLocal;
    bool headForwardReady;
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
            transform.SetPositionAndRotation(placePosition, placeRotation);
        UpdateMouth(dt);
        if (Application.isPlaying)
            UpdateGrab(a);
        UpdateLook(a, dt);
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
        if (grabObject == null || grabPhase < 0f)
            return;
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

        if (grabPhase < 0.4f)
        {
            // Estende o braço até o objeto.
            float w = Mathf.SmoothStep(0f, 1f, grabPhase / 0.4f);
            if (!attached) grabFrom = grabObject.position;
            ArmPose.Solve(a, side, grabFrom, sideDir * 0.3f - Vector3.up, Vector3.zero, w);
            return;
        }

        if (!attached)
        {
            // Pega: o objeto passa a seguir a mão.
            grabObject.SetParent(hand, true);
            attached = true;
        }

        float bring = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((grabPhase - 0.4f) / 0.3f));
        Vector3 target = Vector3.Lerp(grabFrom, readPoint + sideDir * (0.06f * h), bring);
        ArmPose.Solve(a, side, target, sideDir * 0.4f - Vector3.up, Vector3.zero, 1f);
        // A outra mão vem segurar do outro lado.
        ArmPose.Solve(a, other, readPoint - sideDir * (0.06f * h), -sideDir * 0.4f - Vector3.up, Vector3.zero, bring);

        // O objeto fica de frente para o rosto, inclinado como um livro aberto.
        Vector3 toFace = head.position - grabObject.position;
        if (toFace.sqrMagnitude > 0.0001f)
            grabObject.rotation = Quaternion.Slerp(grabObject.rotation,
                Quaternion.LookRotation(-forward, Vector3.Lerp(Vector3.up, toFace.normalized, 0.6f)), bring);
        grabObject.position = Vector3.Lerp(grabObject.position, (hand.position + a.GetBoneTransform(rightHand ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position) * 0.5f + Vector3.up * 0.02f * h, bring);

        CutsceneProp prop = grabObject.GetComponent<CutsceneProp>();
        if (prop != null)
            prop.SetOpen(grabPhase >= 0.7f);
        if (grabPhase >= 0.6f)
            SetLook(grabObject, 1f);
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
            headForwardReady = true;
        }

        CutsceneActor other = lookTarget.GetComponentInParent<CutsceneActor>();
        Vector3 point = other != null && other != this ? other.HeadPosition : lookTarget.position;
        Vector3 wanted = Clamp(point - head.position);

        if (neck != null && neckShare > 0f)
        {
            Vector3 face = head.rotation * headForwardLocal;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(face, wanted), neckShare * appliedWeight) * neck.rotation;
        }
        Vector3 current = head.rotation * headForwardLocal;
        head.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(current, wanted), appliedWeight) * head.rotation;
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
