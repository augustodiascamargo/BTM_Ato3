using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Configurações de Movimento")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.5f;
    [Tooltip("Pulo. Desligado por padrão: os Atos 2 e 3 não têm pulo (o Ato 2 do time tirou o pulo).")]
    public bool canJump = false;
    [Tooltip("Guarda o comando de pulo por um breve instante se ele for apertado antes de tocar o chão.")]
    public float jumpBufferTime = 0.18f;
    [Tooltip("Permite pular por alguns instantes depois de sair de uma borda.")]
    public float coyoteTime = 0.14f;
    public float gravity = -9.81f;
    public float turnSpeed = 720f;

    [Tooltip("Mantém o personagem voltado para a direção horizontal da câmera, inclusive parado.")]
    public bool faceCameraDirection;

    [Header("Combate")]
    [Tooltip("Desligado nas fases furtivas do Ato 2 (sem combate).")]
    public bool combatEnabled = true;
    [Tooltip("Dano causado por um ataque corpo a corpo.")]
    public float attackDamage = 35f;
    [Tooltip("Tempo mínimo entre ataques.")]
    public float attackCooldown = 0.65f;
    [Tooltip("Alcance da área de ataque à frente do jogador.")]
    public float attackRadius = 1.5f;
    [Tooltip("Distância à frente do personagem onde o soco é verificado.")]
    public float attackForwardOffset = 1.05f;
    [Tooltip("Abertura (graus) à frente do personagem em que o soco acerta. O alcance é offset + raio.")]
    [Range(30f, 360f)] public float attackArc = 200f;
    [Tooltip("Clique feito durante o intervalo entre socos fica guardado por este tempo e sai assim que der.")]
    public float attackBufferTime = 0.3f;
    [Tooltip("Inimigo colado (até esta fração do alcance) é atingido mesmo fora do arco.")]
    [Range(0f, 1f)] public float attackCloseRatio = 0.45f;
    [Tooltip("Passo curto em direção ao inimigo no soco, para o combo acompanhar quem recua (0 = desligado).")]
    public float attackLunge = 0f;
    [Tooltip("Distância (até a borda do inimigo) em que o passo para.")]
    public float attackLungeStopDistance = 0.45f;

    [HideInInspector] public bool attackSuppressed;
    public event System.Action<EnemyHealth> Attacked;
    public event System.Action BeforeAttack;

    public void QueueAttack() => attackBufferTimer = attackBufferTime;

    [Tooltip("Velocidade com que o personagem ganha velocidade ao começar a andar.")]
    public float acceleration = 14f;

    [Tooltip("Velocidade com que o personagem para após soltar as teclas.")]
    public float deceleration = 20f;

    [Header("Agachamento")]
    public KeyCode crouchKey = KeyCode.LeftControl;

    [Tooltip("Velocidade do personagem andando agachado.")]
    public float crouchSpeed = 1.5f;

    [Tooltip("Altura normal do Character Controller.")]
    public float standingHeight = 2f;

    [Tooltip("Altura do Character Controller agachado.")]
    public float crouchingHeight = 1.2f;

    [Tooltip("Tempo para abaixar/levantar suavemente.")]
    public float crouchTransitionSpeed = 8f;

    [Tooltip("Distância usada para verificar se existe algo acima do jogador.")]
    public float ceilingCheckDistance = 0.2f;

    [Tooltip("Camadas consideradas como teto.")]
    public LayerMask ceilingLayers = ~0;

    [Tooltip("Escala vertical do personagem ao agachar.")]
    [Range(0.65f, 1f)] public float crouchVisualScale = 0.78f;

    private CharacterController controller;
    private Animator animator;

    private Vector3 velocity;
    private bool isGrounded;
    private float jumpBufferTimer;
    private float coyoteTimer;
    private Vector3 desiredMoveDirection;
    private float currentMoveSpeed;

    private bool isCrouching;
    private bool sprintToggled;
    private bool wantsToStand;
    private float nextAttackTime;
    private float attackBufferTimer;
    private Vector3 lungeVelocity;
    private float lungeTimeLeft;
    private const float LungeDuration = 0.1f;
    private readonly Collider[] standCheckHits = new Collider[16];

    private float originalControllerCenterY;
    private float crouchControllerCenterY;
    private Transform visualModelRoot;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRotation;

    public bool IsCrouching => isCrouching;

    private bool hasCrouchAnimation;

    public static bool IsGameplayBlocked =>
        Time.timeScale <= 0f ||
        PickupToastUI.IsOpen ||
        Act2Inventory.IsOpen ||
        (JournalUI.Instance != null && JournalUI.Instance.IsReading);

    public bool IsSprinting =>
        enabled &&
        !IsGameplayBlocked &&
        sprintToggled &&
        !isCrouching &&
        currentMoveSpeed > walkSpeed + 0.1f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        bool hasCrouchFlag = false, hasCrouchSpeed = false;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.name == "IsCrouching" && parameter.type == AnimatorControllerParameterType.Bool) hasCrouchFlag = true;
            if (parameter.name == "CrouchSpeed" && parameter.type == AnimatorControllerParameterType.Float) hasCrouchSpeed = true;
        }
        hasCrouchAnimation = hasCrouchFlag && hasCrouchSpeed;

        standingHeight = controller.height;

        originalControllerCenterY = controller.center.y;

        RecalculateCrouchCenter();

        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
                continue;

            visualModelRoot = child;
            visualBaseScale = child.localScale;
            visualBaseRotation = child.localRotation;
            break;
        }
    }

    public void SetStandingCapsule(float height, float centerY, float radius)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        standingHeight = height;
        originalControllerCenterY = centerY;
        controller.height = height;
        controller.radius = radius;
        controller.center = new Vector3(controller.center.x, centerY, controller.center.z);
        crouchingHeight = Mathf.Min(crouchingHeight, height * 0.72f);
        RecalculateCrouchCenter();
    }

    private void RecalculateCrouchCenter()
    {
        crouchControllerCenterY =
            originalControllerCenterY -
            (standingHeight - crouchingHeight) / 2f;
    }

    void Update()
    {
        if (IsGameplayBlocked)
            return;

        if (canJump && (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space)))
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

        isGrounded = controller.isGrounded;

        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            if (velocity.y < 0f)
                velocity.y = -2f;
        }
        else
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);

        HandleCrouch();

        Vector2 moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        sprintToggled = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        bool isSprinting = sprintToggled && !isCrouching;

        float targetSpeed;

        if (isCrouching)
        {
            targetSpeed = crouchSpeed;
        }
        else
        {
            targetSpeed =
                isSprinting
                    ? sprintSpeed
                    : walkSpeed;
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Transform cameraTransform =
                Camera.main != null
                    ? Camera.main.transform
                    : null;

            Vector3 cameraForward =
                cameraTransform != null
                    ? cameraTransform.forward
                    : transform.forward;

            Vector3 cameraRight =
                cameraTransform != null
                    ? cameraTransform.right
                    : transform.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;

            cameraForward.Normalize();
            cameraRight.Normalize();

            desiredMoveDirection =
                (
                    cameraRight * moveInput.x +
                    cameraForward * moveInput.y
                ).normalized;
        }

        bool hasMoveInput =
            moveInput.sqrMagnitude > 0.01f;

        float speedChangeRate =
            hasMoveInput
                ? acceleration
                : deceleration;

        float desiredSpeed =
            hasMoveInput
                ? targetSpeed
                : 0f;

        currentMoveSpeed = Mathf.MoveTowards(
            currentMoveSpeed,
            desiredSpeed,
            speedChangeRate * Time.deltaTime
        );

        if (faceCameraDirection || hasMoveInput)
        {
            Vector3 facingDirection = desiredMoveDirection;
            if (faceCameraDirection && Camera.main != null)
                facingDirection = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;

            if (facingDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }
        }

        Vector3 movement =
            currentMoveSpeed > 0.01f
                ? desiredMoveDirection
                : Vector3.zero;

        if (lungeTimeLeft > 0f)
        {
            float step = Mathf.Min(lungeTimeLeft, Time.deltaTime);
            lungeTimeLeft -= step;
            controller.Move(lungeVelocity * step);
        }

        controller.Move(
            movement *
            currentMoveSpeed *
            Time.deltaTime
        );

        float animationSpeed;

        if (isCrouching)
        {
            animationSpeed = movement.sqrMagnitude > 0.01f
                ? Mathf.Clamp01(currentMoveSpeed / sprintSpeed)
                : 0f;
        }
        else
        {
            animationSpeed =
                movement.sqrMagnitude > 0.01f
                    ? Mathf.Clamp01(
                        currentMoveSpeed /
                        sprintSpeed
                    )
                    : 0f;
        }

        animator.SetFloat(
            "Speed",
            animationSpeed,
            0.18f,
            Time.deltaTime
        );

        if (hasCrouchAnimation)
        {
            animator.SetBool("IsCrouching", isCrouching);
            Vector3 planar = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            animator.SetFloat("CrouchSpeed", isCrouching && hasMoveInput && planar.sqrMagnitude > 0.04f
                ? Mathf.Clamp01(planar.magnitude / Mathf.Max(0.01f, crouchSpeed))
                : 0f, 0.08f, Time.deltaTime);
        }

        if (jumpBufferTimer > 0f &&
            coyoteTimer > 0f &&
            !isCrouching)
        {
            velocity.y =
                Mathf.Sqrt(
                    jumpHeight *
                    -2f *
                    gravity
                );

            animator.SetBool(
                "IsJumping",
                true
            );

            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isGrounded = false;
        }

        velocity.y +=
            gravity *
            Time.deltaTime;

        controller.Move(
            velocity *
            Time.deltaTime
        );

        if (controller.isGrounded &&
            velocity.y <= 0f)
        {
            animator.SetBool(
                "IsJumping",
                false
            );
        }

        if (Input.GetMouseButtonDown(0))
            attackBufferTimer = attackBufferTime;
        else
            attackBufferTimer = Mathf.Max(0f, attackBufferTimer - Time.deltaTime);

        if (attackSuppressed)
            attackBufferTimer = 0f;
        else if (attackBufferTimer > 0f && Time.time >= nextAttackTime)
        {
            attackBufferTimer = 0f;
            TryAttack();
        }
    }

    private void TryAttack()
    {
        if (!combatEnabled)
            return;
        if (Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;
        animator.SetTrigger("Attack");
        BeforeAttack?.Invoke();

        EnemyHealth target = FindAttackTarget(out float gap);
        if (target != null)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.0025f)
            {
                transform.rotation = Quaternion.LookRotation(toTarget);
                float lunge = Mathf.Min(attackLunge, gap - attackLungeStopDistance);
                if (lunge > 0.01f)
                {
                    lungeVelocity = toTarget.normalized * (lunge / LungeDuration);
                    lungeTimeLeft = LungeDuration;
                }
            }
            target.TakeDamage(attackDamage);
        }

        Attacked?.Invoke(target);
    }

    private EnemyHealth FindAttackTarget(out float targetGap)
    {
        targetGap = 0f;
        float reach = Mathf.Max(0.1f, attackForwardOffset + attackRadius);
        Transform chestBone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Chest) : null;
        Vector3 origin = chestBone != null ? chestBone.position : transform.position + Vector3.up * 0.55f;
        Collider[] hits = Physics.OverlapSphere(origin, reach, ~0, QueryTriggerInteraction.Ignore);

        EnemyHealth target = null;
        float bestScore = float.PositiveInfinity;
        foreach (Collider hit in hits)
        {
            EnemyHealth enemyHealth = hit.GetComponentInParent<EnemyHealth>();
            if (enemyHealth == null || enemyHealth.IsDead)
                continue;

            Vector3 closest = hit.ClosestPoint(origin);
            Vector3 flat = closest - origin;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (distance > reach)
                continue;

            Vector3 toCenter = enemyHealth.transform.position - transform.position;
            toCenter.y = 0f;
            float angle = toCenter.sqrMagnitude > 0.0001f ? Vector3.Angle(transform.forward, toCenter) : 0f;
            if (angle > attackArc * 0.5f && distance > reach * attackCloseRatio)
                continue;

            float score = distance + angle * 0.01f;
            if (score >= bestScore)
                continue;

            bestScore = score;
            target = enemyHealth;
            targetGap = distance;
        }
        return target;
    }

    private void HandleCrouch()
    {
        if (Input.GetKeyDown(crouchKey))
        {
            if (isCrouching && !wantsToStand)
                wantsToStand = true;
            else if (isCrouching)
                wantsToStand = false;
            else
                isCrouching = true;
        }

        if (isCrouching && wantsToStand && CanStandUp())
        {
            isCrouching = false;
            wantsToStand = false;
        }

        float targetHeight =
            isCrouching
                ? crouchingHeight
                : standingHeight;

        float targetCenterY =
            isCrouching
                ? crouchControllerCenterY
                : originalControllerCenterY;

        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            crouchTransitionSpeed *
            Time.deltaTime
        );

        Vector3 center = controller.center;

        center.y = Mathf.Lerp(
            center.y,
            targetCenterY,
            crouchTransitionSpeed *
            Time.deltaTime
        );

        controller.center = center;

        if (visualModelRoot != null)
        {
            float crouchAmount = hasCrouchAnimation ? 0f : Mathf.InverseLerp(standingHeight, crouchingHeight, controller.height);
            float targetScaleY = Mathf.Lerp(1f, crouchVisualScale, crouchAmount);
            Vector3 targetScale = new Vector3(visualBaseScale.x, visualBaseScale.y * targetScaleY, visualBaseScale.z);
            visualModelRoot.localScale = Vector3.Lerp(visualModelRoot.localScale, targetScale, crouchTransitionSpeed * Time.deltaTime);

            Quaternion targetRotation = visualBaseRotation * Quaternion.Euler(5f * crouchAmount, 0f, 0f);
            visualModelRoot.localRotation = Quaternion.Slerp(visualModelRoot.localRotation, targetRotation, crouchTransitionSpeed * Time.deltaTime);
        }

    }

    private bool CanStandUp()
    {
        Vector3 scale = transform.lossyScale;
        float scaleY = Mathf.Abs(scale.y);
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) * 0.9f;

        Vector3 feet = transform.TransformPoint(controller.center) - Vector3.up * (controller.height * 0.5f * scaleY);
        float standingTop = standingHeight * scaleY + ceilingCheckDistance * 0.25f;

        Vector3 bottom = feet + Vector3.up * (radius + controller.stepOffset * scaleY + 0.02f);
        Vector3 top = feet + Vector3.up * Mathf.Max(standingTop - radius, 0f);
        if (top.y < bottom.y)
            top = bottom;

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, standCheckHits, ceilingLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = standCheckHits[i];
            if (hit == controller || hit.transform.IsChildOf(transform))
                continue;
            return false;
        }
        return true;
    }

    public bool IsMoving()
    {
        return currentMoveSpeed > 0.1f;
    }
}
