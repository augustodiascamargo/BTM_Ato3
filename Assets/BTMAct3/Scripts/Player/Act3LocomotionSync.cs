using UnityEngine;

[DefaultExecutionOrder(50)]
public sealed class Act3LocomotionSync : MonoBehaviour
{
    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int CrouchSpeedId = Animator.StringToHash("CrouchSpeed");
    static readonly int CrouchingId = Animator.StringToHash("IsCrouching");

    PlayerController player;
    Animator animator;
    bool hasCrouch;
    Vector3 lastPosition;
    bool tracking;
    float speed, crouchSpeed;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        animator = GetComponent<Animator>();
        if (player == null || animator == null || animator.runtimeAnimatorController == null)
        {
            enabled = false;
            return;
        }
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.nameHash == CrouchSpeedId && p.type == AnimatorControllerParameterType.Float)
                hasCrouch = true;
    }

    void OnEnable() => tracking = false;

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || !animator.isActiveAndEnabled)
            return;
        Vector3 position = transform.position;
        float actual = tracking ? Vector3.ProjectOnPlane(position - lastPosition, Vector3.up).magnitude / dt : 0f;
        lastPosition = position;
        tracking = true;
        if (actual > 20f)
            actual = 0f;
        float walk = Mathf.Max(0.1f, player.walkSpeed);
        float sprint = Mathf.Max(walk + 0.1f, player.sprintSpeed);
        float wanted = actual <= walk
            ? 0.5f * Mathf.InverseLerp(0f, walk, actual)
            : 0.5f + 0.5f * Mathf.InverseLerp(walk, sprint, actual);
        float blend = 1f - Mathf.Exp(-dt / 0.12f);
        speed = Mathf.Lerp(speed, wanted, blend);
        animator.SetFloat(SpeedId, speed);
        if (!hasCrouch)
            return;
        bool crouching = player.IsCrouching;
        crouchSpeed = Mathf.Lerp(crouchSpeed, crouching ? Mathf.Clamp01(actual / Mathf.Max(0.1f, player.crouchSpeed)) : 0f, blend);
        animator.SetFloat(CrouchSpeedId, crouchSpeed);
        animator.SetBool(CrouchingId, crouching);
    }
}
