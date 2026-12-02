using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyVision))]
[RequireComponent(typeof(EnemyHearing))]
public class EnemyAI : MonoBehaviour
{
    private enum EnemyState
    {
        Patrol,
        Chase,
        Combat,
        Investigate
    }

    [Header("Patrulha")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private float patrolSpeed = 1.6f;

    [Header("Perseguição")]
    [SerializeField] private float losePlayerTime = 4f;
    [SerializeField] private float chaseStoppingDistance = 1.5f;
    [SerializeField] private float chaseSpeed = 3.5f;

    [Header("Combate")]
    [SerializeField] private float combatDistance = 2.4f;
    [SerializeField] private float attackDamage = 14f;
    [SerializeField] private float attackInterval = 1.25f;
    [SerializeField] private float attackWindup = 0.4f;
    [SerializeField] private float rotationSpeed = 8f;

    private NavMeshAgent agent;
    private EnemyVision vision;
    private EnemyHearing hearing;
    private Animator animator;

    private EnemyState currentState;

    private Transform player;

    private int currentPatrolIndex;
    private float patrolWaitTimer;

    private float losePlayerTimer;
    private float attackTimer;

    private Vector3 lastKnownPlayerPosition;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();
        hearing = GetComponent<EnemyHearing>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        FindPlayer();

        currentState = EnemyState.Patrol;

        agent.isStopped = false;
        agent.speed = patrolSpeed;

        GoToNextPatrolPoint();
    }

    private void Update()
    {
        FindPlayer();

        if (SecurityCamera.AlarmedPlayer != null)
            player = SecurityCamera.AlarmedPlayer;

        if (player != null && CanTrackPlayer())
        {
            lastKnownPlayerPosition = player.position;
        }

        if (SecurityCamera.AlarmedPlayer != null &&
            currentState != EnemyState.Chase && currentState != EnemyState.Combat)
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

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private bool CanTrackPlayer()
    {
        return vision.CanSeePlayer ||
            (SecurityCamera.AlarmedPlayer != null && player == SecurityCamera.AlarmedPlayer);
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

        if (patrolPoints == null ||
            patrolPoints.Length == 0)
        {
            return;
        }

        if (agent.pathPending)
            return;

        if (agent.remainingDistance >
            agent.stoppingDistance + 0.1f)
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

            lastKnownPlayerPosition =
                player.position;

            float distance =
                Vector3.Distance(
                    transform.position,
                    player.position
                );

            if (distance <= combatDistance)
            {
                ChangeState(EnemyState.Combat);
                return;
            }

            agent.isStopped = false;

            agent.stoppingDistance =
                chaseStoppingDistance;

            agent.SetDestination(
                player.position
            );

            return;
        }

        losePlayerTimer += Time.deltaTime;

        if (losePlayerTimer < losePlayerTime)
        {
            agent.isStopped = false;

            agent.stoppingDistance =
                chaseStoppingDistance;

            agent.SetDestination(
                lastKnownPlayerPosition
            );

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

        if (!CanTrackPlayer())
        {
            losePlayerTimer += Time.deltaTime;

            if (losePlayerTimer >= losePlayerTime)
            {
                ChangeState(EnemyState.Investigate);
            }

            return;
        }

        losePlayerTimer = 0f;

        float distance =
            Vector3.Distance(
                transform.position,
                player.position
            );

        if (distance > combatDistance)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        agent.isStopped = true;

        FacePlayer();

        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f)
            return;

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = player.GetComponentInChildren<PlayerHealth>();

        if (playerHealth != null)
            playerHealth.TakeDamage(attackDamage);

        if (animator != null && animator.isActiveAndEnabled)
            animator.SetTrigger("Attack");

        attackTimer = attackInterval;
    }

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
            bool destinationOutOfDate = !agent.hasPath ||
                (agent.destination - targetPosition).sqrMagnitude > 0.36f;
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

                agent.stoppingDistance =
                    chaseStoppingDistance;

                losePlayerTimer = 0f;

                break;

            case EnemyState.Combat:

                agent.isStopped = true;

                losePlayerTimer = 0f;
                attackTimer = attackWindup;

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
        if (patrolPoints == null ||
            patrolPoints.Length == 0)
        {
            return;
        }

        Transform target =
            patrolPoints[currentPatrolIndex];

        if (target == null)
            return;

        agent.isStopped = false;

        agent.stoppingDistance = 0f;

        agent.SetDestination(
            target.position
        );

        currentPatrolIndex++;

        if (currentPatrolIndex >=
            patrolPoints.Length)
        {
            currentPatrolIndex = 0;
        }

        patrolWaitTimer = 0f;
    }

    private void FacePlayer()
    {
        Vector3 direction =
            player.position -
            transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction
            );

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed *
                Time.deltaTime
            );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            combatDistance
        );
    }
}
