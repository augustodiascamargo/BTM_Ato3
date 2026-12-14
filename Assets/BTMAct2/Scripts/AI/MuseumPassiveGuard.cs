using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class MuseumPassiveGuard : MonoBehaviour
{
    [SerializeField] private Transform[] route;
    [SerializeField] private float patrolSpeed = 1.25f;
    [SerializeField] private float waitAtPoint = 3.5f;
    [SerializeField] private float waitVariation = 1.2f;
    private NavMeshAgent agent;
    private MuseumGuard guard;
    private Animator animator;
    private Transform player;
    private int nextPoint;
    private float waitTimer;
    private float reactionTimer;
    private float reactionCooldown;
    private float stuckTime;
    private float routeRetry;
    private Quaternion restFacing;
    private bool travelling;
    private bool hasSpeed;
    private bool initialized;
    private float animatorSpeed;
    private Vector3 lastPosition;
    private bool reactingToSwap;
    private float mirrorCheckUntil;
    private float noiseUntil;
    private float noiseCooldownUntil;
    private Vector3 noiseTarget;
    private void OnEnable() { NoiseEmitter.NoiseMade += InvestigateNoise; }
    private void InvestigateNoise(Vector3 position, float radius)
    {
        if (Act2FinalMuseumGameplay.IsRevoltsSafeZone(position)) return;
        if (agent == null || !agent.isOnNavMesh || IsCheckingMirror || reactionTimer > 0 ||
            Time.time < noiseCooldownUntil || Time.timeScale == 0 ||
            Vector3.Distance(transform.position, position) > Mathf.Min(radius, 10f)) return;
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 1.5f, agent.areaMask)) return;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return;
        float length = 0;
        for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i-1], path.corners[i]);
        if (length > 14f) return;
        noiseTarget = hit.position;
        noiseUntil = Time.time + 9f;
        noiseCooldownUntil = Time.time + 12f;
        travelling = false;
        agent.speed = patrolSpeed;
        agent.updateRotation = true;
        agent.isStopped = false;
        agent.SetPath(path);
    }
    public bool IsCheckingMirror { get; private set; }

    public bool InvestigateMirror(Vector3 position)
    {
        if (Act2FinalMuseumGameplay.IsRevoltsSafeZone(position)) return false;
        if (agent == null || !agent.isOnNavMesh ||
            !NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, agent.areaMask)) return false;
        var path = new NavMeshPath();
        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        IsCheckingMirror = true;
        mirrorCheckUntil = Time.time + 8f;
        reactionTimer = 0f;
        agent.speed = 3.5f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 1.6f;
        agent.updateRotation = true;
        agent.isStopped = false;
        agent.SetPath(path);
        return true;
    }
    public void NoticeBodySwap(Transform target)
    {
        player = target;
        reactionTimer = 3f;
        reactionCooldown = 8f;
        reactingToSwap = true;
    }
    public bool ControlsFacing => initialized && agent != null && agent.isOnNavMesh;

    public static bool PlaceAgent(NavMeshAgent agent, Vector3 near, float radius)
    {
        if (agent == null) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
        bool found = NavMesh.SamplePosition(near, out NavMeshHit hit, radius, filter);
        if (!found)
        {
            for (int i = 0; i < NavMesh.GetSettingsCount() && !found; i++)
            {
                int type = NavMesh.GetSettingsByIndex(i).agentTypeID;
                if (type == agent.agentTypeID) continue;
                filter.agentTypeID = type;
                if (NavMesh.SamplePosition(near, out hit, radius, filter))
                {
                    found = true;
                    agent.enabled = false;
                    agent.agentTypeID = type;
                }
            }
        }
        if (!found)
        {
            agent.enabled = false;
            return false;
        }
        if (agent.enabled && agent.isOnNavMesh) return agent.Warp(hit.position);
        agent.enabled = false;
        agent.transform.position = hit.position;
        agent.enabled = true;
        return agent.isOnNavMesh;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        guard = GetComponent<MuseumGuard>();
    }

    public void Configure(Transform[] points, float initialPause)
    {
        route = points;
        waitTimer = initialPause;
        initialized = false;
        travelling = false;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animatorSpeed = animator.speed;
            foreach (var parameter in animator.parameters)
                if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float) hasSpeed = true;
        }
        restFacing = transform.rotation;
        agent.speed = patrolSpeed;
        agent.acceleration = 2.2f;
        agent.angularSpeed = 140f;
        agent.stoppingDistance = 0.25f;
        agent.autoBraking = true;
        agent.radius = 0.35f;
        agent.height = 1.8f;
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (agent == null || route == null || route.Length == 0) return;
        if (!agent.enabled || !agent.isOnNavMesh)
        {
            if (Time.time < routeRetry) return;
            if (!PlaceAgent(agent, transform.position, 6f))
            {
                routeRetry = Time.time + 3f;
                return;
            }
            routeRetry = 0f;
        }
        if (!initialized) { agent.isStopped = true; initialized = true; }
        bool paused = (PickupToastUI.IsOpen && !PickupToastUI.IsLiveConversation) || Act2Inventory.IsOpen ||
            (JournalUI.Instance != null && JournalUI.Instance.IsReading) ||
            (Act2MissionFlow.Instance != null && Act2MissionFlow.Instance.IsComplete);
        if (paused)
        {
            agent.isStopped = true;
            if (animator != null) animator.speed = 0;
            lastPosition = transform.position;
            return;
        }
        if (animator != null) animator.speed = animatorSpeed;
        if (IsCheckingMirror)
        {
            if (Time.time >= mirrorCheckUntil || (!agent.pathPending &&
                (agent.pathStatus != NavMeshPathStatus.PathComplete || agent.remainingDistance <= agent.stoppingDistance + 0.15f)))
            {
                IsCheckingMirror = false;
                agent.ResetPath();
                agent.isStopped = true;
                agent.speed = patrolSpeed;
                agent.acceleration = 2.2f;
                agent.stoppingDistance = 0.25f;
                travelling = false;
                restFacing = transform.rotation;
                waitTimer = 4f;
            }
            AnimateSpeed();
            return;
        }
        if (player == null)
        {
            var target = GameObject.FindGameObjectWithTag("Player");
            if (target != null) player = target.transform;
        }
        reactionCooldown = Mathf.Max(0, reactionCooldown - Time.deltaTime);
        bool watching = guard != null && player != null && guard.CanSee(player) &&
            Act2StealthMeter.Instance != null && Act2StealthMeter.Instance.IsActive;
        if (!Act2BodySwapTransition.IsPlaying && watching && reactionCooldown <= 0 && reactionTimer <= 0)
        {
            bool suspicious = MuseumGuard.IsActingSuspicious(player.gameObject, out _, out _, out _);
            reactionTimer = suspicious ? 2.2f : 0.9f;
            reactionCooldown = suspicious ? 8f : 14f;
        }
        if (reactionTimer > 0)
        {
            reactionTimer -= Time.deltaTime;
            agent.isStopped = true;
            agent.updateRotation = false;
            if (watching || (reactingToSwap && player != null && guard.CanSee(player)))
            {
                Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
                if (direction.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 110f * Time.deltaTime);
            }
            AnimateSpeed();
            return;
        }
        reactingToSwap = false;
        if (noiseUntil > 0)
        {
            if (Time.time < noiseUntil)
            {
                agent.updateRotation = true;
                agent.isStopped = !agent.pathPending && agent.remainingDistance <= 0.6f;
                if (agent.isStopped)
                {
                    Vector3 facing = Vector3.ProjectOnPlane(noiseTarget - transform.position, Vector3.up);
                    if (facing.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), 140f * Time.deltaTime);
                }
                AnimateSpeed();
                return;
            }
            noiseUntil = 0;
            agent.ResetPath();
            travelling = false;
            waitTimer = 0;
        }
        if (!travelling)
        {
            agent.isStopped = true;
            agent.updateRotation = false;
            waitTimer -= Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                restFacing * Quaternion.Euler(0, Mathf.Sin(Time.time * 0.75f) * 22f, 0), 55f * Time.deltaTime);
            if (waitTimer <= 0) GoToNextPoint();
        }
        else
        {
            agent.updateRotation = true;
            agent.isStopped = false;
            if (!agent.pathPending && (agent.pathStatus != NavMeshPathStatus.PathComplete ||
                agent.remainingDistance <= agent.stoppingDistance + 0.1f))
            {
                travelling = false;
                agent.isStopped = true;
                restFacing = transform.rotation;
                waitTimer = Random.Range(waitAtPoint - waitVariation, waitAtPoint + waitVariation);
            }
            if (!agent.pathPending && Vector3.Distance(lastPosition, transform.position) < 0.003f)
                stuckTime += Time.deltaTime;
            else stuckTime = 0;
            if (stuckTime > 4f)
            {
                agent.ResetPath(); travelling = false; waitTimer = 1f; stuckTime = 0;
            }
        }
        AnimateSpeed();
    }

    private void GoToNextPoint()
    {
        if (Time.time < routeRetry) return;
        for (int attempt = 0; attempt < route.Length; attempt++)
        {
            var point = route[nextPoint % route.Length];
            nextPoint = (nextPoint + 1) % route.Length;
            if (point == null || !NavMesh.SamplePosition(point.position, out NavMeshHit hit, 2.5f, agent.areaMask)) continue;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            agent.updateRotation = true;
            agent.isStopped = false;
            agent.SetPath(path);
            travelling = true;
            return;
        }
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(2.5f, 6f);
            Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.5f, agent.areaMask)) continue;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            agent.updateRotation = true;
            agent.isStopped = false;
            agent.SetPath(path);
            travelling = true;
            return;
        }
        routeRetry = Time.time + 3f;
        waitTimer = 3f;
    }

    private void AnimateSpeed()
    {
        float speed = Vector3.Distance(transform.position, lastPosition) / Mathf.Max(Time.deltaTime, 0.001f);
        lastPosition = transform.position;
        if (animator != null && hasSpeed)
        {
            animator.speed = animatorSpeed * (IsCheckingMirror ? 1.5f : 1f);
            animator.SetFloat("Speed", Mathf.Clamp01(speed / patrolSpeed), 0.18f, Time.deltaTime);
        }
    }

    private void OnDisable()
    {
        NoiseEmitter.NoiseMade -= InvestigateNoise;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        if (animator != null) animator.speed = animatorSpeed;
    }
}
