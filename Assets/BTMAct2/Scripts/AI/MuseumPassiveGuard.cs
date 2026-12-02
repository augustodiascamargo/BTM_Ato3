using UnityEngine;
using UnityEngine.AI;

/// <summary>Patrulha e percebe Ethan sem atacar nem causar dano.</summary>
[RequireComponent(typeof(NavMeshAgent), typeof(EnemyVision))]
public sealed class MuseumPassiveGuard : MonoBehaviour
{
    [SerializeField] Transform[] route;
    [SerializeField] float patrolSpeed = 1.35f;
    [SerializeField] float waitAtPoint = 2.5f;
    NavMeshAgent agent;
    EnemyVision vision;
    int nextPoint;
    float waitTimer;
    bool reacting;

    void Awake() { agent = GetComponent<NavMeshAgent>(); vision = GetComponent<EnemyVision>(); }

    void Start()
    {
        agent.speed = patrolSpeed;
        agent.stoppingDistance = 0.2f;
        agent.isStopped = true;
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh || route == null || route.Length == 0) return;
        if (vision.CanSeePlayer)
        {
            agent.isStopped = true;
            reacting = true;
            waitTimer = 0f;
            return;
        }
        if (reacting)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer < 1.8f) return;
            reacting = false;
            agent.isStopped = false;
            GoToNextPoint();
            return;
        }
        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.12f) return;
        waitTimer += Time.deltaTime;
        if (waitTimer >= waitAtPoint) GoToNextPoint();
    }

    void GoToNextPoint()
    {
        waitTimer = 0f;
        for (int attempt = 0; attempt < route.Length; attempt++)
        {
            Transform point = route[nextPoint % route.Length];
            nextPoint = (nextPoint + 1) % route.Length;
            if (point == null || !NavMesh.SamplePosition(point.position, out NavMeshHit hit, 2f, agent.areaMask)) continue;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            return;
        }
    }
}
