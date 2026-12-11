using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(A1EnemyVision))]
[RequireComponent(typeof(A1EnemyHearing))]
public class A1EnemyAI : MonoBehaviour
{
    private enum EnemyState
    {
        Patrol,
        Chase,
        Combat,
        Investigate
    }

    [Header("Patrulha")]
    [SerializeField]
    private Transform[] patrolPoints;
    [SerializeField]
    private float patrolWaitTime = 2f;
    [SerializeField]
    private float patrolSpeed = 1.6f;
    [Header("Perseguição")]
    [SerializeField]
    private float losePlayerTime = 4f;
    [SerializeField]
    private float chaseStoppingDistance = 1.5f;
    [SerializeField]
    private float chaseSpeed = 3.5f;
    [Header("Combate")]
    [SerializeField]
    private float combatDistance = 2.4f;
    [SerializeField]
    private float attackDamage = 1f;
    [SerializeField]
    private float attackInterval = 1.25f;
    [SerializeField]
    private float attackWindup = 0.4f;
    [SerializeField]
    private float rotationSpeed = 8f;
    [Header("Detecção")]
    [SerializeField, Min(0.1f)]
    private float guardDetectionSeconds = 5f;
    [SerializeField, Min(0.5f)]
    private float stealthPassRadius = 3.4f;
    private NavMeshAgent agent;
    private A1EnemyVision vision;
    private A1EnemyHearing hearing;
    private CombatAnimationDriver combatAnimation;
    private bool stoppedForHit;
    private bool wasStoppedBeforeHit;
    private EnemyState currentState;
    private Transform player;
    private int currentPatrolIndex;
    private float patrolWaitTimer;
    private float losePlayerTimer;
    private float attackTimer;
    private float guardDetectionTimer;
    private bool guardDetectionDamageApplied;
    private bool attackInProgress;
    private bool stealthRangeEntered;
    private bool stealthPassCompromised;
    private bool stealthBonusAwarded;
    private Renderer[] visualRenderers;
    private MaterialPropertyBlock[] originalRendererProperties;
    private MaterialPropertyBlock flashProperties;
    private Vector3 lastKnownPlayerPosition;
    private bool factoryDuel;
    private float openingDelay;
    public bool HasDetectedPlayer { get; private set; }
    public float DetectionProgress => player != null && vision != null && vision.CanSeePlayer ? 1f : 0f;

    public static float GetPlayerExposure(Transform targetPlayer)
    {
        if (targetPlayer == null)
            return 0f;
        A1EnemyAI[] guards = FindObjectsOfType<A1EnemyAI>();
        float exposure = 0f;
        for (int i = 0; i < guards.Length; i++)
        {
            if (guards[i] != null && guards[i].player == targetPlayer)
                exposure = Mathf.Max(exposure, guards[i].DetectionProgress);
        }

        return exposure;
    }

    public static float GetPlayerStealthExposure(Transform target)
    {
        float result = 0f;
        foreach (var guard in FindObjectsByType<A1EnemyAI>(FindObjectsSortMode.None))
            if (guard.isActiveAndEnabled && guard.player == target && guard.vision != null && guard.vision.enabled && guard.vision.CanSeePlayer)
                result = Mathf.Max(result, Mathf.Clamp01(guard.guardDetectionTimer / guard.guardDetectionSeconds));
        return result;
    }

    private void Awake()
    {
        // Unity objects must be created in a lifecycle callback, not while the
        // MonoBehaviour instance is being constructed.
        flashProperties = new MaterialPropertyBlock();
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<A1EnemyVision>();
        hearing = GetComponent<A1EnemyHearing>();
        visualRenderers = GetComponentsInChildren<Renderer>(true);
        originalRendererProperties = new MaterialPropertyBlock[visualRenderers.Length];
        for (int i = 0; i < visualRenderers.Length; i++)
        {
            originalRendererProperties[i] = new MaterialPropertyBlock();
            visualRenderers[i].GetPropertyBlock(originalRendererProperties[i]);
        }
    }

    private void Start()
    {
        combatAnimation = CombatAnimationDriver.Ensure(gameObject);
        FindPlayer();
        currentState = EnemyState.Patrol;
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        if (factoryDuel)
        {
            ChangeState(EnemyState.Chase);
            return;
        }
        GoToNextPatrolPoint();
    }

    public void ConfigureFactoryDuel(Transform opponent, float firstAttackDelay)
    {
        factoryDuel = true;
        player = opponent;
        openingDelay = firstAttackDelay;
        combatDistance = 1.45f;
        chaseStoppingDistance = 1.02f;
        attackInterval = 1.45f;
        attackWindup = .48f;
    }

    private void Update()
    {
        combatAnimation.SetCombat(currentState == EnemyState.Combat);
        if (combatAnimation.IsDead)
            return;
        if (combatAnimation.IsReacting)
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                if (!stoppedForHit)
                    wasStoppedBeforeHit = agent.isStopped;
                agent.isStopped = true;
                stoppedForHit = true;
            }

            return;
        }

        if (stoppedForHit)
        {
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = wasStoppedBeforeHit;
            stoppedForHit = false;
        }

        FindPlayer();
        if (!factoryDuel)
        {
            UpdateGuardDetection();
            UpdateStealthPass();
        }
        if (A1SecurityCamera.AlarmedPlayer != null)
            player = A1SecurityCamera.AlarmedPlayer;
        if (player != null && CanTrackPlayer())
        {
            lastKnownPlayerPosition = player.position;
        }

        if (A1SecurityCamera.AlarmedPlayer != null && currentState != EnemyState.Chase && currentState != EnemyState.Combat)
            ChangeState(EnemyState.Chase);
        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.Chase:
                UpdateChase();
                break;
            case EnemyState.Combat:
                UpdateCombat();
                break;
            case EnemyState.Investigate:
                UpdateInvestigate();
                break;
        }
    }

    private void FindPlayer()
    {
        if (player != null)
            return;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private bool CanTrackPlayer()
    {
        return factoryDuel || HasDetectedPlayer || (player != null && vision != null && vision.enabled && vision.CanSeePlayer) || (A1SecurityCamera.AlarmedPlayer != null && player == A1SecurityCamera.AlarmedPlayer);
    }

    private void UpdateGuardDetection()
    {
        if (player == null || vision == null || !vision.enabled || !vision.CanSeePlayer)
        {
            guardDetectionTimer = 0f;
            guardDetectionDamageApplied = false;
            HasDetectedPlayer = false;
            return;
        }

        // Detecção, perseguição e alerta são imediatos; o tempo configurado
        // controla apenas o dano causado por permanecer exposto.
        HasDetectedPlayer = true;
        guardDetectionTimer += Time.deltaTime;
        if (guardDetectionTimer < guardDetectionSeconds)
            return;
        if (guardDetectionDamageApplied)
            return;
        A1PlayerHealth playerHealth = player.GetComponent<A1PlayerHealth>();
        if (playerHealth == null)
            playerHealth = player.GetComponentInChildren<A1PlayerHealth>();
        if (playerHealth != null && !playerHealth.IsDead)
            playerHealth.HandleSecurityDetection(1f);
        guardDetectionDamageApplied = true;
    }

    private void UpdateStealthPass()
    {
        if (player == null)
            return;
        bool near = (player.position - transform.position).sqrMagnitude <= stealthPassRadius * stealthPassRadius;
        if (near)
        {
            stealthRangeEntered = true;
            if (HasDetectedPlayer || A1SecurityCamera.AlarmedPlayer == player)
                stealthPassCompromised = true;
            return;
        }

        if (!stealthRangeEntered)
            return;
        if (!stealthPassCompromised && !stealthBonusAwarded)
        {
            FuryMeter meter = player.GetComponent<FuryMeter>();
            if (meter != null)
                meter.AddStealthBonus(0.5f);
            stealthBonusAwarded = true;
        }

        stealthRangeEntered = false;
        stealthPassCompromised = false;
    }

    private void UpdatePatrol()
    {
        if (CanTrackPlayer())
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (hearing.IsInvestigating)
        {
            ChangeState(EnemyState.Investigate);
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            return;
        }

        if (agent.pathPending)
            return;
        if (agent.remainingDistance > agent.stoppingDistance + 0.1f)
        {
            return;
        }

        patrolWaitTimer += Time.deltaTime;
        if (patrolWaitTimer >= patrolWaitTime)
        {
            GoToNextPatrolPoint();
        }
    }

    private void UpdateChase()
    {
        if (player == null)
        {
            ChangeState(EnemyState.Investigate);
            return;
        }

        if (CanTrackPlayer())
        {
            losePlayerTimer = 0f;
            lastKnownPlayerPosition = player.position;
            if (PlayerDistance() <= combatDistance && (!factoryDuel || HasClearStrike()))
            {
                ChangeState(EnemyState.Combat);
                return;
            }

            agent.isStopped = false;
            agent.stoppingDistance = chaseStoppingDistance;
            agent.SetDestination(player.position);
            return;
        }

        losePlayerTimer += Time.deltaTime;
        if (losePlayerTimer < losePlayerTime)
        {
            agent.isStopped = false;
            agent.stoppingDistance = chaseStoppingDistance;
            agent.SetDestination(lastKnownPlayerPosition);
            return;
        }

        ChangeState(EnemyState.Investigate);
    }

    private void UpdateCombat()
    {
        if (player == null)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        if (factoryDuel && attackInProgress)
            return;

        if (PlayerDistance() > combatDistance || (factoryDuel && !HasClearStrike()))
        {
            if (CanTrackPlayer())
            {
                ChangeState(EnemyState.Chase);
                return;
            }

            losePlayerTimer += Time.deltaTime;
            if (losePlayerTimer >= losePlayerTime)
                ChangeState(EnemyState.Investigate);
            return;
        }

        // Depois que o inimigo entra em combate, pequenas falhas de visão não
        // devem interromper o ciclo de ataques enquanto o jogador está ao alcance.
        losePlayerTimer = 0f;
        agent.isStopped = true;
        FacePlayer();
        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f || attackInProgress)
            return;
        StartCoroutine(AttackWithWarning());
    }

    private IEnumerator AttackWithWarning()
    {
        attackInProgress = true;
        if (currentState == EnemyState.Combat)
            combatAnimation.PlayAttack();
        float elapsed = 0f;
        float warningDuration = Mathf.Max(0.2f, attackWindup);
        while (elapsed < warningDuration)
        {
            if (!factoryDuel)
                SetAttackWarning(Mathf.FloorToInt(elapsed / 0.09f) % 2 == 0);
            elapsed += Time.deltaTime;
            yield return null;
        }

        SetAttackWarning(false);
        // O estado pode alternar brevemente entre combate e perseguição na
        // borda do alcance. Conclui o golpe avisado se o jogador ainda estiver
        // perto o suficiente, sem cancelar ataques por essa oscilação.
        if (isActiveAndEnabled && !combatAnimation.IsDead && !combatAnimation.IsReacting && player != null &&
            PlayerDistance() <= combatDistance + 0.2f && (!factoryDuel || CanLandFactoryStrike()))
        {
            A1PlayerHealth playerHealth = player.GetComponent<A1PlayerHealth>();
            if (playerHealth == null)
                playerHealth = player.GetComponentInChildren<A1PlayerHealth>();
            A1PlayerController playerController = player.GetComponent<A1PlayerController>();
            bool blocked = playerController != null && (playerController.IsDodgeInvulnerable || playerController.TryBlockIncomingHit(transform.position));
            if (playerHealth != null && !blocked)
            {
                if (playerController != null && playerController.CharacterRole == A1PlayerCharacterRole.Ethan)
                    playerHealth.HandleSecurityDetection();
                else
                    playerHealth.TakeDamage(attackDamage);
            }
        }

        attackTimer = attackInterval;
        attackInProgress = false;
    }

    private float PlayerDistance()
    {
        Vector3 offset = player.position - transform.position;
        return factoryDuel ? Vector3.ProjectOnPlane(offset, Vector3.up).magnitude : offset.magnitude;
    }

    private bool HasClearStrike()
    {
        Vector3 origin = transform.position + Vector3.up * 1.15f;
        Vector3 target = player.TryGetComponent<CharacterController>(out var body) ? body.bounds.center : player.position;
        return Mathf.Abs(target.y - origin.y) < 1f &&
            (!Physics.Linecast(origin, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.transform == player || hit.transform.IsChildOf(player));
    }

    private bool CanLandFactoryStrike()
    {
        Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
        return Vector3.Angle(transform.forward, direction) <= 58f && HasClearStrike();
    }

    private void SetAttackWarning(bool enabled)
    {
        if (visualRenderers == null)
            return;
        for (int i = 0; i < visualRenderers.Length; i++)
        {
            Renderer visual = visualRenderers[i];
            if (visual == null)
                continue;
            if (!enabled)
            {
                visual.SetPropertyBlock(originalRendererProperties[i]);
                continue;
            }

            visual.GetPropertyBlock(flashProperties);
            flashProperties.SetColor("_Color", new Color(1f, 0.82f, 0.08f, 1f));
            flashProperties.SetColor("_BaseColor", new Color(1f, 0.82f, 0.08f, 1f));
            flashProperties.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.02f, 1f));
            visual.SetPropertyBlock(flashProperties);
        }
    }

    public void InterruptAttack()
    {
        StopAllCoroutines();
        SetAttackWarning(false);
        attackInProgress = false;
        attackTimer = attackInterval;
    }

    private void OnDisable() => InterruptAttack();

    private void UpdateInvestigate()
    {
        // Se enxergar o Player durante a investigação,
        // abandona o barulho e começa a perseguir.
        if (CanTrackPlayer())
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        if (hearing.IsInvestigating)
        {
            agent.speed = hearing.IsFollowingThrownObject ? chaseSpeed : patrolSpeed;
            if (hearing.ReachedNoisePosition)
            {
                agent.isStopped = true;
                return;
            }

            agent.isStopped = false;
            Vector3 targetPosition = hearing.InvestigationPosition;
            bool destinationOutOfDate = !agent.hasPath || (agent.destination - targetPosition).sqrMagnitude > 0.36f;
            if (!agent.pathPending && destinationOutOfDate)
                agent.SetDestination(targetPosition);
            return;
        }

        // Terminou de investigar.
        // Volta para a patrulha.
        ChangeState(EnemyState.Patrol);
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState)
            return;
        currentState = newState;
        switch (currentState)
        {
            case EnemyState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0f;
                patrolWaitTimer = 0f;
                GoToNextPatrolPoint();
                break;
            case EnemyState.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = chaseStoppingDistance;
                losePlayerTimer = 0f;
                break;
            case EnemyState.Combat:
                agent.isStopped = true;
                losePlayerTimer = 0f;
                if (factoryDuel)
                {
                    attackTimer = Mathf.Max(attackTimer, openingDelay, .2f);
                    openingDelay = 0f;
                }
                else
                    attackTimer = 0f;
                break;
            case EnemyState.Investigate:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0f;
                if (hearing.IsInvestigating)
                    agent.SetDestination(hearing.InvestigationPosition);
                break;
        }
    }

    private void GoToNextPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            return;
        }

        Transform target = patrolPoints[currentPatrolIndex];
        if (target == null)
            return;
        agent.isStopped = false;
        agent.stoppingDistance = 0f;
        agent.SetDestination(target.position);
        currentPatrolIndex++;
        if (currentPatrolIndex >= patrolPoints.Length)
        {
            currentPatrolIndex = 0;
        }

        patrolWaitTimer = 0f;
    }

    private void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, combatDistance);
    }
}
