using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(A1PlayerController), typeof(Animator))]
public sealed class A1Act3Combat : MonoBehaviour
{
    [SerializeField]
    float comboWindow = 0.9f;
    [SerializeField]
    float guardBlendSpeed = 10f;
    public static A1Act3Combat Instance { get; private set; }
    /// <summary>O terceiro golpe usa a animação de duas mãos já disponível no projeto.</summary>
    public bool LastWasFinisher => comboIndex == 2 && Time.time - lastSwing < 0.6f;
    public int ComboIndex => comboIndex;
    public bool HasGuardPose => isActiveAndEnabled && guardWeight > 0.001f;

    Animator animator;
    A1PlayerHealth health;
    A1Act3Defense defense;
    A1PlayerPickup pickup;
    int comboIndex = -1;
    float lastSwing;
    float guardWeight;

    void Awake()
    {
        Instance = this;
        animator = GetComponent<Animator>();
        health = GetComponent<A1PlayerHealth>();
        defense = GetComponent<A1Act3Defense>();
        pickup = GetComponent<A1PlayerPickup>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // Chamado somente após o A1PlayerController aceitar o ataque (cooldown, defesa e menus).
    public void PlayAcceptedAttack(CombatAnimationDriver driver)
    {
        comboIndex = comboIndex >= 0 && Time.time - lastSwing <= comboWindow ? (comboIndex + 1) % 3 : 0;
        lastSwing = Time.time;
        driver.PlayComboAttack(comboIndex);
    }

    void Update()
    {
        if (defense == null)
            defense = GetComponent<A1Act3Defense>();
        var controller = GetComponent<A1PlayerController>();
        bool guarding = controller.isActiveAndEnabled && !A1PlayerController.IsGameplayBlocked && (health == null || !health.IsDead) && defense != null && defense.IsBlocking;
        guardWeight = Mathf.MoveTowards(guardWeight, guarding ? 1f : 0f, guardBlendSpeed * Time.deltaTime);
    }

    /// <summary>Pose de defesa: mãos fechadas na frente do rosto, cotovelos para baixo.</summary>
    void OnAnimatorIK(int layerIndex)
    {
        if (animator == null || !animator.isHuman || layerIndex != 0 || (pickup != null && pickup.HasCarryPose))
            return;
        if (guardWeight <= 0.001f)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            return;
        }

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (chest == null)
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        Transform foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        if (head == null || chest == null || foot == null)
            return;
        // Medidas pela altura do corpo (a versão anterior usava a distância cabeça–peito,
        // pequena demais, e as mãos entravam no rosto).
        float h = Mathf.Max(0.5f, head.position.y - foot.position.y);
        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 fists = head.position + forward * h * 0.2f - Vector3.up * h * 0.06f;
        Place(
            AvatarIKGoal.LeftHand,
            AvatarIKHint.LeftElbow,
            fists - right * h * 0.07f,
            chest.position - right * h * 0.2f - Vector3.up * h * 0.12f + forward * h * 0.08f);
        Place(
            AvatarIKGoal.RightHand,
            AvatarIKHint.RightElbow,
            fists + right * h * 0.07f,
            chest.position + right * h * 0.2f - Vector3.up * h * 0.12f + forward * h * 0.08f);
    }

    void Place(AvatarIKGoal hand, AvatarIKHint elbow, Vector3 handPosition, Vector3 elbowPosition)
    {
        // Só posição: girar o pulso por IK deixava a mão torcida.
        animator.SetIKPositionWeight(hand, guardWeight * 0.85f);
        animator.SetIKRotationWeight(hand, 0f);
        animator.SetIKPosition(hand, handPosition);
        animator.SetIKHintPositionWeight(elbow, guardWeight * 0.7f);
        animator.SetIKHintPosition(elbow, elbowPosition);
    }
}
