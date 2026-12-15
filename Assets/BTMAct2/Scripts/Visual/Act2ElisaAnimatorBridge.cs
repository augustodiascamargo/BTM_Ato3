using UnityEngine;

public sealed class Act2ElisaAnimatorBridge : MonoBehaviour
{
    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int CrouchSpeedId = Animator.StringToHash("CrouchSpeed");
    static readonly int CrouchingId = Animator.StringToHash("IsCrouching");
    static readonly int DeadId = Animator.StringToHash("IsDead");

    PlayerController player;
    Animator target;
    Vector3 lastPosition;
    bool tracking;

    public void Bind(PlayerController source, Animator animator)
    {
        player = source;
        target = animator;
        tracking = false;
    }

    void LateUpdate()
    {
        if (player == null || target == null || !target.isActiveAndEnabled) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 position = player.transform.position;
        Vector3 moved = Vector3.ProjectOnPlane(position - lastPosition, Vector3.up);
        float speed = tracking ? moved.magnitude / dt : 0f;
        lastPosition = position;
        tracking = true;
        if (speed > 20f) speed = 0f;
        float walk = Mathf.Max(0.1f, player.walkSpeed);
        float sprint = Mathf.Max(walk + 0.1f, player.sprintSpeed);
        float animation = speed <= walk
            ? 0.5f * Mathf.InverseLerp(0f, walk, speed)
            : 0.5f + 0.5f * Mathf.InverseLerp(walk, sprint, speed);
        bool crouching = player.IsCrouching;
        target.SetFloat(SpeedId, animation, 0.12f, dt);
        target.SetFloat(CrouchSpeedId, crouching ? Mathf.Clamp01(speed / Mathf.Max(0.1f, player.crouchSpeed)) : 0f, 0.12f, dt);
        target.SetBool(CrouchingId, crouching);
        target.SetBool(DeadId, false);
    }
}
