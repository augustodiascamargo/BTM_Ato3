using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyHearing : MonoBehaviour
{
    [Header("Audição")]
    [SerializeField] private float hearingRange = 10f;
    [SerializeField] private float investigationDuration = 3f;

    public bool IsInvestigating { get; private set; }
    public bool ReachedNoisePosition { get; private set; }
    public Vector3 LastNoisePosition { get; private set; }
    public bool IsFollowingThrownObject => trackedThrowable != null;
    public Vector3 InvestigationPosition => trackedThrowable != null
        ? GetWalkablePosition(trackedThrowable.position)
        : LastNoisePosition;

    private NavMeshAgent agent;
    private float investigationTimer;
    private Rigidbody trackedThrowable;

    public event Action<Vector3> NoiseInvestigated;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        NoiseEmitter.NoiseMade += HearNoise;
        NoiseEmitter.ThrowableThrown += HearThrownObject;
    }

    private void OnDisable()
    {
        NoiseEmitter.NoiseMade -= HearNoise;
        NoiseEmitter.ThrowableThrown -= HearThrownObject;
    }

    private void Update()
    {
        if (!IsInvestigating || !agent.isOnNavMesh)
            return;

        if (trackedThrowable != null)
        {
            LastNoisePosition = InvestigationPosition;
            ReachedNoisePosition = false;

            // Continua acompanhando a caixa durante o voo, os quique e o rolamento.
            if (!trackedThrowable.IsSleeping())
                return;

            trackedThrowable = null;
        }

        if (!ReachedNoisePosition)
        {
            if (agent.pathPending)
                return;

            float distanceToNoise = agent.hasPath
                ? agent.remainingDistance
                : Vector3.Distance(agent.nextPosition, LastNoisePosition);
            if (float.IsInfinity(distanceToNoise) ||
                distanceToNoise > agent.stoppingDistance + 0.1f)
            {
                return;
            }

            ReachedNoisePosition = true;
            investigationTimer = investigationDuration;

            return;
        }

        investigationTimer -= Time.deltaTime;

        if (investigationTimer <= 0f)
        {
            IsInvestigating = false;
            ReachedNoisePosition = false;

            NoiseInvestigated?.Invoke(LastNoisePosition);
        }
    }

    private void HearNoise(
        Vector3 noisePosition,
        float noiseRadius)
    {
        float distanceToNoise =
            Vector3.Distance(
                transform.position,
                noisePosition
            );

        if (distanceToNoise > hearingRange ||
            distanceToNoise > noiseRadius)
        {
            return;
        }

        if (!agent.isOnNavMesh)
            return;

        LastNoisePosition = noisePosition;

        IsInvestigating = true;
        ReachedNoisePosition = false;
        if (trackedThrowable == null)
            agent.SetDestination(GetWalkablePosition(noisePosition));
    }

    private void HearThrownObject(Rigidbody throwable)
    {
        if (throwable == null || !agent.isOnNavMesh)
            return;

        float distanceToThrowable = Vector3.Distance(transform.position, throwable.position);
        float throwHearingRange = Mathf.Max(hearingRange, 32f);
        if (distanceToThrowable > throwHearingRange)
            return;

        trackedThrowable = throwable;
        LastNoisePosition = GetWalkablePosition(throwable.position);
        IsInvestigating = true;
        ReachedNoisePosition = false;
        agent.SetDestination(LastNoisePosition);
    }

    private Vector3 GetWalkablePosition(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, agent.areaMask))
            return hit.position;

        return position;
    }

    public void StopInvestigation()
    {
        IsInvestigating = false;
        ReachedNoisePosition = false;
        trackedThrowable = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color =
            new Color(0f, 0.6f, 1f, 0.2f);

        Gizmos.DrawSphere(
            transform.position,
            hearingRange
        );
    }
}
