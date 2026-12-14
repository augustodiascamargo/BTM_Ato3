using UnityEngine;

[DefaultExecutionOrder(-40)]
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

        controller.attackSuppressed = Act3Cards.IsPlaying || (pickup != null && pickup.IsHolding) ||
                                      (defense != null && defense.IsBlocking) ||
                                      (Act3FreeFlow.Instance != null && Act3FreeFlow.Instance.IsDashing);

        if (hasBlock && defense != null)
            animator.SetBool(BlockHash, defense.IsBlocking);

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

        ArmPose.Solve(animator, ArmPose.Side.Left, fists - right * (arm * guardSpread),
            -right * 0.3f - Vector3.up, -right, guardWeight, guardMaxReach);
        ArmPose.Solve(animator, ArmPose.Side.Right, fists + right * (arm * guardSpread),
            right * 0.3f - Vector3.up, right, guardWeight, guardMaxReach);
    }
}
