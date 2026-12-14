using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(A1PlayerController))]
public sealed class A1Act3AimFacing : MonoBehaviour
{
    [Tooltip("Ligado: fica sempre de frente para a mira (anda de costas ao recuar). Desligado: só vira no soco e na defesa.")]
    [SerializeField]
    bool alwaysFaceAim = false;
    [SerializeField, Min(0f)]
    float turnSpeed = 16f;
    [SerializeField, Min(0f)]
    float assistRange = 2f;
    [SerializeField, Range(0f, 180f)]
    float assistAngle = 70f;
    A1PlayerController controller;
    A1CombatLockOn lockOn;

    void Awake()
    {
        controller = GetComponent<A1PlayerController>();
        lockOn = GetComponent<A1CombatLockOn>();
    }

    public bool TryGetFacing(out Vector3 forward)
    {
        forward = Vector3.zero;
        if (!isActiveAndEnabled || !controller.CanFight || A1PlayerController.IsGameplayBlocked || Camera.main == null)
            return false;
        forward = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
        return forward.sqrMagnitude > 0.001f;
    }

    public bool FaceMovement()
    {
        if (!(alwaysFaceAim || controller.IsDefending) || !TryGetFacing(out Vector3 forward))
            return false;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), turnSpeed * Time.deltaTime);
        return true;
    }

    public void FaceAttack()
    {
        if (!TryGetFacing(out Vector3 forward))
            return;
        if (lockOn != null && lockOn.Target != null)
        {
            Vector3 toTarget = Vector3.ProjectOnPlane(lockOn.Target.transform.position - transform.position, Vector3.up);
            if (toTarget.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toTarget);
            return;
        }

        float best = float.PositiveInfinity;
        Vector3 direction = forward;
        foreach (Collider body in Physics.OverlapSphere(transform.position, assistRange, ~0, QueryTriggerInteraction.Ignore))
        {
            A1EnemyHealth enemy = body.GetComponentInParent<A1EnemyHealth>();
            if (enemy == null || !enemy.IsTargetable || lockOn == null || !lockOn.HasLineOfSight(enemy))
                continue;
            Vector3 delta = Vector3.ProjectOnPlane(enemy.transform.position - transform.position, Vector3.up);
            float distance = delta.magnitude;
            float angle = Vector3.Angle(forward, delta);
            float score = angle + distance * 20f;
            if (distance < 0.05f || distance > assistRange || angle > assistAngle || score >= best)
                continue;
            best = score;
            direction = delta;
        }

        transform.rotation = Quaternion.LookRotation(direction);
    }
}
