using UnityEngine;
using UnityEngine.AI;

public class NpcPatrol : MonoBehaviour
{
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 0.8f;
    [SerializeField, Min(0f)]
    private float pauseAtPoint = 2f;
    [SerializeField, Min(0.1f)]
    private float turnSpeed = 220f;
    [SerializeField, Range(0.5f, 0.75f)]
    private float walkAnimationSpeed = 0.62f;
    private Vector3[] route = new Vector3[0];
    public Vector3[] Route => (Vector3[])route.Clone();
    private int destinationIndex;
    private float pauseUntil;
    private Animator animator;
    private int speedParameter = -1;
    private float currentSpeed;
    private bool localRoute;
    private CharacterController playerBody;
    private float bodyRadius;

    public void SetWalkBlend(float blend)
    {
        walkAnimationSpeed = Mathf.Clamp(blend, .5f, .75f);
    }

    public void SetRoute(Vector3[] patrolRoute)
    {
        route = patrolRoute != null ? (Vector3[])patrolRoute.Clone() : new Vector3[0];
        destinationIndex = route.Length > 1 ? 1 : 0;
    }

    internal bool TryConfigureLocalRoute(Vector3 direction, float distance, NavMeshQueryFilter filter, float delay)
    {
        if (!NavMesh.SamplePosition(transform.position, out var start, .65f, filter)) return false;
        direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        foreach (Vector3 heading in new[] { direction, -direction, side, -side })
        {
            Vector3 end = start.position + heading * distance;
            if (NavMesh.Raycast(start.position, end, out var boundary, filter))
                end = boundary.position - heading * .12f;
            if (Vector3.Dot(end - start.position, heading) < .55f ||
                !NavMesh.SamplePosition(end, out var destination, .20f, filter) ||
                Mathf.Abs(destination.position.y - start.position.y) > .15f)
                continue;

            float floor = transform.position.y;
            var home = new Vector3(start.position.x, floor, start.position.z);
            transform.position = home;
            SetRoute(new[] { home, new Vector3(destination.position.x, floor, destination.position.z) });
            SetWalkBlend(.5f);
            moveSpeed = .70f;
            pauseUntil = Time.time + delay;
            localRoute = true;
            bodyRadius = TryGetComponent<CapsuleCollider>(out var body) ? body.radius : .30f;
            return true;
        }
        return false;
    }

    protected void Start()
    {
        if (localRoute)
            playerBody = FindAnyObjectByType<A1PlayerController>()?.GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null)
            return;
        animator.applyRootMotion = false;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float)
            {
                speedParameter = Animator.StringToHash(parameter.name);
                break;
            }
        }
    }

    protected void Update()
    {
        if (route.Length < 2 || Time.timeScale <= 0f)
            return;
        if (Time.time < pauseUntil)
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 2.5f);
            SetAnimationSpeed(0f);
            return;
        }

        Vector3 destination = route[destinationIndex];
        Vector3 direction = destination - transform.position;
        direction.y = 0f;
        if (PlayerIsInTheWay(direction))
        {
            currentSpeed = 0f;
            SetAnimationSpeed(0f);
            return;
        }
        if (direction.sqrMagnitude <= 0.04f)
        {
            transform.position = new Vector3(destination.x, transform.position.y, destination.z);
            destinationIndex = (destinationIndex + 1) % route.Length;
            pauseUntil = Time.time + pauseAtPoint;
            SetAnimationSpeed(0f);
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        float turnAmount = Mathf.Clamp01(1f - Quaternion.Angle(transform.rotation, targetRotation) / 100f);
        float arrival = Mathf.Clamp01(direction.magnitude / .8f);
        currentSpeed = Mathf.MoveTowards(currentSpeed, moveSpeed * turnAmount * arrival, Time.deltaTime * 1.8f);
        Vector3 step = direction.normalized * currentSpeed * Time.deltaTime;
        if (step.sqrMagnitude > direction.sqrMagnitude)
            step = direction;
        transform.position += step;
        SetAnimationSpeed(walkAnimationSpeed * currentSpeed / Mathf.Max(.1f, moveSpeed));
    }

    private bool PlayerIsInTheWay(Vector3 direction)
    {
        if (playerBody == null || !playerBody.enabled) return false;
        Vector3 offset = playerBody.bounds.center - transform.position;
        if (Mathf.Abs(offset.y) > 1.65f) return false;
        offset.y = 0f;
        float clearance = bodyRadius + playerBody.bounds.extents.x + .24f;
        return offset.sqrMagnitude < clearance * clearance && Vector3.Dot(offset, direction) > 0f;
    }

    private void SetAnimationSpeed(float speed)
    {
        if (animator != null && speedParameter != -1)
            animator.SetFloat(speedParameter, speed, .16f, Time.deltaTime);
    }
}
