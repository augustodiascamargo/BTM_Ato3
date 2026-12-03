using UnityEngine;

/// <summary>
/// Animação do combate do jogador no Ato 3:
/// - combo de 3 golpes (esquerdo, direito, empurrão) dentro de uma janela curta;
/// - pose de defesa: braços sobem e cobrem o rosto (IK) enquanto o botão direito está segurado;
/// - reação a dano (animação, tremor e flash vermelho).
/// Os estados novos vêm do controller criado em "Beyond The Mirror/Ato 3/4. Criar animações de combate".
/// Sem esse controller, o combo e a reação a dano ficam desligados, mas a pose de defesa funciona.
/// </summary>
[DefaultExecutionOrder(-40)] // decide se pode socar antes do PlayerController ler o clique
[RequireComponent(typeof(PlayerController), typeof(Animator))]
public sealed class Act3Combat : MonoBehaviour
{
    [SerializeField] float comboWindow = 0.9f;
    [SerializeField] float guardBlendSpeed = 10f;

    [Header("Pose de defesa (frações do comprimento do braço)")]
    [Tooltip("Punhos à frente do rosto.")]
    [SerializeField] float guardForward = 0.35f;
    [Tooltip("Punhos abaixo da base da cabeça (altura do queixo).")]
    [SerializeField] float guardDrop = 0.3f;
    [Tooltip("Distância de cada punho até o meio do rosto.")]
    [SerializeField] float guardSpread = 0.2f;
    [Tooltip("Distância máxima ombro→punho: abaixo de ~0,7 o cotovelo fica bem dobrado (guarda fechada).")]
    [SerializeField, Range(0.4f, 0.95f)] float guardMaxReach = 0.7f;
    [Tooltip("Mantém o punho fechado por este tempo depois de cada soco.")]
    [SerializeField] float fistAfterPunch = 0.8f;
    [Tooltip("Quanto os dedos fecham segurando objeto (a pose de agarrar fecha demais para uma caixa).")]
    [SerializeField, Range(0f, 1f)] float gripAmount = 0.55f;

    public static Act3Combat Instance { get; private set; }
    /// <summary>Último golpe foi o 3º do combo (empurrão): guardas recuam mais.</summary>
    public bool LastWasFinisher => comboIndex == 2 && Time.time - lastSwing < 0.6f;

    Animator animator;
    PlayerController controller;
    PlayerHealth health;
    PlayerPickup pickup;
    Act3Defense defense;
    bool hasAttackIndex, hasHit, hasBlock, hasHandPose;
    int handLayer = -1;
    int comboIndex = -1;
    float lastSwing;
    float lastHealth;
    float guardWeight;

    static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");
    static readonly int HitHash = Animator.StringToHash("Hit");
    static readonly int BlockHash = Animator.StringToHash("Block");
    static readonly int HandPoseHash = Animator.StringToHash("HandPose");

    void Awake()
    {
        Instance = this;
        animator = GetComponent<Animator>();
        controller = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();
        pickup = GetComponent<PlayerPickup>();
        defense = GetComponent<Act3Defense>();
        if (animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == AttackIndexHash) hasAttackIndex = true;
                if (p.nameHash == HitHash) hasHit = true;
                if (p.nameHash == BlockHash) hasBlock = true;
                if (p.nameHash == HandPoseHash) hasHandPose = true;
            }
        handLayer = animator.GetLayerIndex("Maos");
    }

    void OnEnable()
    {
        if (controller != null) controller.Attacked += OnAttacked;
    }

    void OnDisable()
    {
        if (controller != null)
        {
            controller.Attacked -= OnAttacked;
            controller.attackSuppressed = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// O combo só avança quando o soco sai de verdade (o PlayerController respeita o intervalo entre socos).
    /// Antes ele avançava a cada clique, e os cliques no intervalo trocavam o golpe sem dar dano.
    /// O PlayerController já disparou o gatilho "Attack" neste quadro; o índice entra antes de o Animator avaliar.
    /// </summary>
    void OnAttacked(EnemyHealth target)
    {
        comboIndex = Time.time - lastSwing <= comboWindow ? (comboIndex + 1) % 3 : 0;
        lastSwing = Time.time;
        if (hasAttackIndex)
            animator.SetInteger(AttackIndexHash, comboIndex);
    }

    void Start()
    {
        if (health != null)
            lastHealth = health.CurrentHealth;
    }

    void Update()
    {
        if (defense == null)
            defense = GetComponent<Act3Defense>();

        // Sem soco durante cartas, defendendo ou segurando objeto (antes o dano saía mesmo assim, sem animação).
        controller.attackSuppressed = Act3Cards.IsPlaying || (pickup != null && pickup.IsHolding) ||
                                      (defense != null && defense.IsBlocking) ||
                                      (Act3FreeFlow.Instance != null && Act3FreeFlow.Instance.IsDashing);

        if (hasBlock && defense != null)
            animator.SetBool(BlockHash, defense.IsBlocking);

        // Dedos (camada "Maos"): 2 = segurando objeto, 1 = punho (defesa e logo depois de socar), 0 = livre.
        if (hasHandPose)
        {
            bool holding = pickup != null && pickup.IsHolding;
            bool fist = (defense != null && defense.IsBlocking) || Time.time - lastSwing < fistAfterPunch;
            animator.SetInteger(HandPoseHash, holding ? 2 : fist ? 1 : 0);
            if (handLayer >= 0)
                animator.SetLayerWeight(handLayer, holding ? gripAmount : 1f);
        }

        if (health != null)
        {
            if (health.CurrentHealth < lastHealth && !health.IsDead)
            {
                if (hasHit) animator.SetTrigger(HitHash);
                Act3Juice.Shake(0.12f, 0.25f);
                Act3Hud.DamageFlash();
            }
            lastHealth = health.CurrentHealth;
        }

        float target = defense != null && defense.IsBlocking ? 1f : 0f;
        guardWeight = Mathf.MoveTowards(guardWeight, target, guardBlendSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Guarda de boxe: punhos fechados na altura do queixo, à frente do rosto, cotovelos para baixo e
    /// perto do corpo, pulsos retos. Aplicada direto nos ossos depois da animação e do IK.
    /// As medidas são frações do comprimento do braço, então servem para qualquer escala de personagem
    /// (antes eram frações da altura e, na Elisa, os braços ficavam quase esticados com as mãos abertas).
    /// </summary>
    void LateUpdate()
    {
        if (!animator.isHuman || guardWeight <= 0.001f)
            return;

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        float arm = ArmPose.Length(animator);
        if (head == null || arm <= 0f)
            return;

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 chin = neck != null ? Vector3.Lerp(neck.position, head.position, 0.7f) : head.position;
        Vector3 fists = chin + forward * (arm * guardForward) - Vector3.up * (arm * guardDrop);

        // Cotovelos para baixo e um pouco para fora; nós dos dedos com a palma virada para o rosto.
        ArmPose.Solve(animator, ArmPose.Side.Left, fists - right * (arm * guardSpread),
            -right * 0.3f - Vector3.up, -right, guardWeight, guardMaxReach);
        ArmPose.Solve(animator, ArmPose.Side.Right, fists + right * (arm * guardSpread),
            right * 0.3f - Vector3.up, right, guardWeight, guardMaxReach);
    }
}
