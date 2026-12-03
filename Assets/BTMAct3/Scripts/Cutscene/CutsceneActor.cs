using UnityEngine;

/// <summary>
/// Personagem que atua em cutscene. Coloque no objeto raiz do personagem (o mesmo do Animator).
/// - Olhar: vira cabeça e pescoço para um alvo (trilha "Olhar" da Timeline), com limites para não quebrar
///   o pescoço. Feito direto nos ossos depois da animação, porque o IK do Animator não roda quando a
///   Timeline controla o personagem.
/// - Andar: a trilha "Mover ator" move o personagem e liga a animação de andar pelo parâmetro "Speed"
///   (para personagens com o controller de parado/andar). Com uma trilha de Animation na Timeline,
///   o clipe dela manda na animação.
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

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    Transform lookTarget;
    float lookWeight, appliedWeight;
    Vector3 headForwardLocal;
    bool headForwardReady;
    bool hasSpeed;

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
    }

    /// <summary>Alvo para olhar (null = parar de olhar) e o quanto olhar (0 a 1).</summary>
    public void SetLook(Transform target, float weight)
    {
        if (target != null)
            lookTarget = target;
        lookWeight = target != null ? Mathf.Clamp01(weight) : 0f;
    }

    /// <summary>Parâmetro "Speed" do Animator (0 = parado; ~1 = andando).</summary>
    public void SetWalkSpeed(float speed)
    {
        if (hasSpeed && Animator != null && Animator.isActiveAndEnabled)
            Animator.SetFloat(SpeedHash, speed);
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

    void LateUpdate()
    {
        float dt = Application.isPlaying ? Time.deltaTime : 1f;
        appliedWeight = Mathf.MoveTowards(appliedWeight, lookWeight, blendSpeed * dt);
        Animator a = Animator;
        if (appliedWeight <= 0.001f || lookTarget == null || a == null || !a.isHuman)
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
