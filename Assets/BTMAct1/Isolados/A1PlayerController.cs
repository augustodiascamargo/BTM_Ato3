using UnityEngine;

public enum A1PlayerCharacterRole
{
    Elisa,
    Ethan
}

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class A1PlayerController : MonoBehaviour
{
    [Header("Personagem")]
    [SerializeField]
    private A1PlayerCharacterRole characterRole = A1PlayerCharacterRole.Elisa;
    [Header("Configurações de Movimento")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 6f;
    public float gravity = -9.81f;
    public float turnSpeed = 720f;
    [Header("Combate")]
    [Tooltip("Dano causado por um ataque corpo a corpo.")]
    public float attackDamage = 35f;
    [Tooltip("Tempo mínimo entre ataques.")]
    public float attackCooldown = 0.65f;
    [Tooltip("Alcance da área de ataque à frente do jogador.")]
    public float attackRadius = 1.5f;
    public float attackForwardOffset = 1.05f;
    [Header("Defesa")]
    [SerializeField, Min(1)]
    private int hitsToBreakDefense = 3;
    [SerializeField, Min(0.1f)]
    private float defenseBreakDuration = 3f;
    [SerializeField, Min(0f)]
    private float defenseRecoverAfter = 4f;
    [SerializeField, Range(0f, 180f)]
    private float defenseAngle = 75f;
    private float lastBlockedAt;
    [Header("Esquiva")]
    [SerializeField, Min(1f)]
    private float dodgeSpeed = 14f;
    [SerializeField, Min(0.05f)]
    private float dodgeDuration = 0.22f;
    [SerializeField, Min(0f)]
    private float dodgeCooldown = 0.75f;
    [SerializeField, Min(0f)]
    private float dodgeInvulnerableSeconds = 0.35f;
    private float dodgeInvulnerableUntil;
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
    private CharacterController controller;
    private Animator animator;
    private PlayerFootstepAudio footstepAudio;
    private A1CombatLockOn combatLock;
    private CombatAnimationDriver combatAnimation;
    private A1Act3Combat act3Combat;
    private A1Act3AimFacing aimFacing;
    private A1PlayerPickup pickup;
    private float verticalSpeed;
    private Vector3 desiredMoveDirection;
    private float currentMoveSpeed;
    private bool isCrouching;
    private float nextAttackTime;
    private int blockedHits;
    private float defenseBrokenUntil;
    private float furyBuffUntil;
    private float furyDamageMultiplier = 1f;
    private float furySpeedMultiplier = 1f;
    private Vector3 dodgeDirection;
    private float dodgeEndsAt;
    private float nextDodgeTime;
    private bool isDodging;
    public bool IsDefending { get; private set; }
    public bool IsDefenseBroken => Time.time < defenseBrokenUntil;
    public bool IsFuryBuffActive => Time.time < furyBuffUntil;
    public int BlockedHits => blockedHits;
    public int HitsToBreakDefense => hitsToBreakDefense;
    public bool IsDodgeInvulnerable => isActiveAndEnabled && CanFight && Time.time < dodgeInvulnerableUntil;

    private float originalControllerCenterY;
    private float crouchControllerCenterY;
    private Transform visualModelRoot;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRotation;
    public bool IsCrouching => isCrouching;
    public A1PlayerCharacterRole CharacterRole => characterRole;
    public bool CanFight => characterRole == A1PlayerCharacterRole.Elisa;
    private A1EnemyHealth LockedTarget => CanFight && combatLock != null ? combatLock.Target : null;
    public static bool IsGameplayBlocked => Time.timeScale <= 0f || (A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) || A1PickupToastUI.IsOpen || PlayerInventory.IsOpen || MuseumDialogueUI.IsOpen || MuseumExhibitUI.IsOpen;

    public void SetCharacterRole(A1PlayerCharacterRole role)
    {
        characterRole = role;
        IsDefending = false;
        blockedHits = 0;
        isDodging = false;
        dodgeInvulnerableUntil = 0f;
        if (!CanFight && combatLock != null)
            combatLock.Release();
        GetComponent<A1PlayerHealth>()?.ApplyCharacterRole();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        combatAnimation = CombatAnimationDriver.Ensure(gameObject);
        combatLock = GetComponent<A1CombatLockOn>();
        if (combatLock == null)
            combatLock = gameObject.AddComponent<A1CombatLockOn>();
        A1Act3Character.Ensure(gameObject);
        act3Combat = GetComponent<A1Act3Combat>();
        aimFacing = GetComponent<A1Act3AimFacing>();
        pickup = GetComponent<A1PlayerPickup>();
        footstepAudio = GetComponent<PlayerFootstepAudio>();
        if (footstepAudio == null)
            footstepAudio = gameObject.AddComponent<PlayerFootstepAudio>();
        standingHeight = controller.height;
        originalControllerCenterY = controller.center.y;
        crouchControllerCenterY = originalControllerCenterY - (standingHeight - crouchingHeight) / 2f;
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            var visual = child.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (visual == null || !visual.enabled)
                continue;
            visualModelRoot = child;
            visualBaseScale = child.localScale;
            visualBaseRotation = child.localRotation;
            break;
        }
    }

    void Update()
    {
        if (combatLock != null)
            combatLock.Tick();
        if (IsGameplayBlocked || (GetComponent<A1PlayerHealth>() != null && GetComponent<A1PlayerHealth>().IsDead))
        {
            IsDefending = false;
            currentMoveSpeed = 0f;
            animator.SetFloat("Speed", 0f);
            animator.SetFloat("CrouchSpeed", 0f);
            footstepAudio.Halt();
            return;
        }

        if (blockedHits > 0 && Time.time - lastBlockedAt >= defenseRecoverAfter)
            blockedHits = 0;
        IsDefending = CanFight && !isCrouching && !isDodging && Input.GetMouseButton(1) && !IsDefenseBroken && (pickup == null || !pickup.IsHolding);
        combatAnimation.SetCombat(CanFight && (IsDefending || LockedTarget != null));
        if (combatAnimation.IsReacting)
        {
            IsDefending = false;
            isDodging = false;
            currentMoveSpeed = 0f;
            animator.SetFloat("Speed", 0f);
            MoveWithGravity(Vector3.zero);
            footstepAudio.Halt();
            return;
        }

        HandleCrouch();
        Vector2 moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        bool sprintRequested = Input.GetKey(KeyCode.LeftShift);
        MovePlayer(moveInput, sprintRequested, Input.GetKeyDown(KeyCode.Q));
        if (CanFight && Input.GetMouseButtonDown(0) && !IsDefending)
            TryAttack();
    }

    private void MovePlayer(Vector2 moveInput, bool sprintRequested, bool dodgeRequested)
    {
        bool isSprinting = sprintRequested && !isCrouching;
        float targetSpeed;
        if (isCrouching)
        {
            targetSpeed = crouchSpeed;
        }
        else
        {
            targetSpeed = isSprinting ? sprintSpeed : walkSpeed;
        }

        if (IsFuryBuffActive)
            targetSpeed *= furySpeedMultiplier;
        if (moveInput.sqrMagnitude > 0.01f)
        {
            Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
            Vector3 cameraForward = cameraTransform != null ? cameraTransform.forward : transform.forward;
            Vector3 cameraRight = cameraTransform != null ? cameraTransform.right : transform.right;
            cameraForward.y = 0f;
            cameraRight.y = 0f;
            cameraForward.Normalize();
            cameraRight.Normalize();
            desiredMoveDirection = (cameraRight * moveInput.x + cameraForward * moveInput.y).normalized;
        }

        bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;
        if (dodgeRequested)
            TryDodge(hasMoveInput ? desiredMoveDirection : Vector3.zero);
        if (isDodging && Time.time >= dodgeEndsAt)
            isDodging = false;
        float speedChangeRate = hasMoveInput ? acceleration : deceleration;
        float desiredSpeed = hasMoveInput ? targetSpeed : 0f;
        currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, desiredSpeed, speedChangeRate * Time.deltaTime);
        A1EnemyHealth lockedTarget = LockedTarget;
        Vector3 facingDirection = lockedTarget != null ? Vector3.ProjectOnPlane(lockedTarget.transform.position - transform.position, Vector3.up) : desiredMoveDirection;
        bool facingAim = lockedTarget == null && aimFacing != null && aimFacing.FaceMovement();
        if (!facingAim && (lockedTarget != null || hasMoveInput) && facingDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        Vector3 movement = isDodging ? dodgeDirection : currentMoveSpeed > 0.01f ? desiredMoveDirection : Vector3.zero;
        Vector3 previousPosition = transform.position;
        MoveWithGravity(movement * (isDodging ? dodgeSpeed : currentMoveSpeed));
        // Use the distance the capsule actually covered after collision and ground settling.
        Vector3 displacement = Vector3.ProjectOnPlane(transform.position - previousPosition, Vector3.up);
        float actualMoveSpeed = Time.deltaTime > 0f ? displacement.magnitude / Time.deltaTime : 0f;
        animator.SetFloat("CrouchSpeed", Mathf.Clamp01(actualMoveSpeed / Mathf.Max(0.1f, crouchSpeed)), 0.12f, Time.deltaTime);
        float animationSpeed = actualMoveSpeed <= walkSpeed
            ? .5f * Mathf.InverseLerp(0f, walkSpeed, actualMoveSpeed)
            : .5f + .5f * Mathf.InverseLerp(walkSpeed, Mathf.Max(sprintSpeed, walkSpeed + .1f), actualMoveSpeed);
        animator.SetFloat("Speed", animationSpeed, .12f, Time.deltaTime);

        footstepAudio.TickMovement(actualMoveSpeed, controller.isGrounded && !isDodging, isCrouching, Time.deltaTime);
    }

    private void MoveWithGravity(Vector3 horizontalVelocity)
    {
        verticalSpeed = controller.isGrounded ? -2f : verticalSpeed + gravity * Time.deltaTime;
        controller.Move((horizontalVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    private void OnDisable()
    {
        IsDefending = false;
        isDodging = false;
        dodgeInvulnerableUntil = 0f;
        if (visualModelRoot != null && GetComponent<A1PlayerHealth>() != null && GetComponent<A1PlayerHealth>().IsDead)
        {
            visualModelRoot.localScale = visualBaseScale;
            visualModelRoot.localRotation = visualBaseRotation;
        }

        if (footstepAudio != null)
            footstepAudio.Halt();
        if (combatLock != null)
            combatLock.Release();
    }

    public bool TryDodge(Vector3 movementDirection)
    {
        if (!isActiveAndEnabled || controller == null || !controller.enabled || IsGameplayBlocked || isCrouching || IsDefending || Time.time < nextDodgeTime || (GetComponent<A1PlayerHealth>() != null && GetComponent<A1PlayerHealth>().IsDead) || (combatAnimation != null && combatAnimation.IsReacting))
            return false;
        movementDirection = Vector3.ProjectOnPlane(movementDirection, Vector3.up);
        dodgeDirection = movementDirection.sqrMagnitude > 0.01f ? movementDirection.normalized : -transform.forward;
        dodgeEndsAt = Time.time + dodgeDuration;
        dodgeInvulnerableUntil = Time.time + dodgeInvulnerableSeconds;
        nextDodgeTime = Time.time + dodgeCooldown;
        isDodging = true;
        return true;
    }

    /// <summary>O terceiro golpe frontal é bloqueado e quebra a guarda para os golpes seguintes.</summary>
    public bool TryBlockIncomingHit(Vector3 attackerPosition)
    {
        if (!isActiveAndEnabled || !CanFight || IsGameplayBlocked || !IsDefending || IsDefenseBroken || (pickup != null && pickup.IsHolding) || IsDodgeInvulnerable)
            return false;
        Vector3 toAttacker = Vector3.ProjectOnPlane(attackerPosition - transform.position, Vector3.up);
        if (Vector3.Angle(transform.forward, toAttacker) > defenseAngle)
            return false;
        blockedHits++;
        lastBlockedAt = Time.time;
        if (blockedHits < hitsToBreakDefense)
            return true;
        blockedHits = 0;
        defenseBrokenUntil = Time.time + defenseBreakDuration;
        IsDefending = false;
        return true;
    }

    public void ActivateFuryBuff(float duration, float damageMultiplier, float speedMultiplier)
    {
        furyBuffUntil = Time.time + Mathf.Max(0f, duration);
        furyDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        furySpeedMultiplier = Mathf.Max(1f, speedMultiplier);
    }

    private void TryAttack()
    {
        if (!CanFight || IsGameplayBlocked || Time.time < nextAttackTime || IsDefending || isDodging || (pickup != null && pickup.IsHolding) || (combatAnimation != null && (combatAnimation.IsReacting || combatAnimation.IsDead)))
            return;
        // Existing attacks are standing clips; never stand into a low ceiling to attack.
        if (isCrouching && !TrySetCrouching(false))
            return;
        nextAttackTime = Time.time + attackCooldown;
        if (aimFacing != null)
            aimFacing.FaceAttack();
        if (act3Combat != null && act3Combat.isActiveAndEnabled)
            act3Combat.PlayAcceptedAttack(combatAnimation);
        else
            combatAnimation.PlayAttack();
        Vector3 attackCenter = transform.position + Vector3.up * 0.55f + transform.forward * attackForwardOffset;
        Collider[] hits = Physics.OverlapSphere(attackCenter, attackRadius, ~0, QueryTriggerInteraction.Ignore);
        A1EnemyHealth target = null;
        A1EnemyHealth lockedTarget = LockedTarget;
        float closestDistance = float.PositiveInfinity;
        foreach (Collider hit in hits)
        {
            A1EnemyHealth enemyHealth = hit.GetComponentInParent<A1EnemyHealth>();
            if (enemyHealth == null || !enemyHealth.IsTargetable || (lockedTarget != null && enemyHealth != lockedTarget) || (combatLock != null && !combatLock.HasLineOfSight(enemyHealth)))
                continue;
            float distance = (enemyHealth.transform.position - attackCenter).sqrMagnitude;
            if (distance >= closestDistance)
                continue;
            closestDistance = distance;
            target = enemyHealth;
        }

        if (target != null)
        {
            if (lockedTarget == null && combatLock != null)
                combatLock.TryLock(target);
            float previousHealth = target.CurrentHealth;
            target.TakeDamage(attackDamage * (IsFuryBuffActive ? furyDamageMultiplier : 1f));
            if (target.CurrentHealth < previousHealth)
                GetComponent<A1Act3Fury>()?.AddHitBonus();
        }
    }

    private void HandleCrouch()
    {
        if (Input.GetKeyDown(crouchKey))
            TrySetCrouching(!isCrouching);
        animator.SetBool("IsCrouching", isCrouching);
        float targetHeight = isCrouching ? crouchingHeight : standingHeight;
        float targetCenterY = isCrouching ? crouchControllerCenterY : originalControllerCenterY;
        controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        Vector3 center = controller.center;
        center.y = Mathf.Lerp(center.y, targetCenterY, crouchTransitionSpeed * Time.deltaTime);
        controller.center = center;
        if (visualModelRoot != null)
        {
            float targetScaleY = isDodging ? 0.94f : 1f;
            Vector3 targetScale = new Vector3(visualBaseScale.x, visualBaseScale.y * targetScaleY, visualBaseScale.z);
            visualModelRoot.localScale = Vector3.Lerp(visualModelRoot.localScale, targetScale, crouchTransitionSpeed * Time.deltaTime);
            Vector3 localDodgeDirection = isDodging ? transform.InverseTransformDirection(dodgeDirection) : Vector3.zero;
            Quaternion dodgeLean = Quaternion.Euler(-8f * localDodgeDirection.z, 0f, -12f * localDodgeDirection.x);
            Quaternion targetRotation = visualBaseRotation * dodgeLean;
            visualModelRoot.localRotation = Quaternion.Slerp(visualModelRoot.localRotation, targetRotation, crouchTransitionSpeed * Time.deltaTime);
        }
    }

    public bool TrySetCrouching(bool crouch)
    {
        if (controller == null || animator == null)
            return false;
        if (!crouch && isCrouching && !CanStandUp())
            return false;
        isCrouching = crouch;
        animator.SetBool("IsCrouching", crouch);
        return true;
    }

    private bool CanStandUp()
    {
        float scaleY = Mathf.Abs(transform.lossyScale.y);
        float radius = controller.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        Vector3 standingCenter = controller.center;
        standingCenter.y = originalControllerCenterY;
        Vector3 bottom = transform.TransformPoint(controller.center) + transform.up * (controller.height * scaleY * 0.5f - radius);
        Vector3 top = transform.TransformPoint(standingCenter) + transform.up * (standingHeight * scaleY * 0.5f - radius);
        foreach (Collider obstacle in Physics.OverlapCapsule(bottom, top, radius * 0.95f, ceilingLayers, QueryTriggerInteraction.Ignore))
            if (!obstacle.transform.IsChildOf(transform))
                return false;
        return true;
    }

    public bool IsMoving()
    {
        return controller != null && Vector3.ProjectOnPlane(controller.velocity, Vector3.up).sqrMagnitude > .01f;
    }
}
