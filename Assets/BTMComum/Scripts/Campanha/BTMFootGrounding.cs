using UnityEngine;

[DefaultExecutionOrder(1000)]
public sealed class BTMFootGrounding : MonoBehaviour
{
    const float Tolerance = 0.02f;
    static readonly int CrouchingId = Animator.StringToHash("IsCrouching");

    Animator animator;
    CharacterController controller;
    Transform leftFoot, rightFoot, leftToes, rightToes;
    Vector3 basePosition;
    Vector3 lastSet;
    bool hasBase;
    bool hasCrouchParameter;
    bool calibrated;
    float bias;
    float lift;

    public void Init(Animator target, CharacterController owner)
    {
        animator = target;
        controller = owner;
        leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
        rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.nameHash == CrouchingId && parameter.type == AnimatorControllerParameterType.Bool)
                hasCrouchParameter = true;
    }

    void LateUpdate()
    {
        if (animator == null || controller == null || leftFoot == null || rightFoot == null || transform.parent == null) return;
        if (!hasBase || (transform.localPosition - lastSet).sqrMagnitude > 0.000001f)
        {
            basePosition = transform.localPosition;
            hasBase = true;
            lift = 0f;
        }

        float raw = Mathf.Min(Sole(leftFoot, leftToes), Sole(rightFoot, rightToes)) - lift;
        float scaleY = controller.transform.lossyScale.y;
        Vector3 centre = controller.transform.TransformPoint(controller.center);
        float ground = centre.y - controller.height * scaleY * 0.5f;
        bool crouching = hasCrouchParameter && animator.isActiveAndEnabled && animator.GetBool(CrouchingId);
        bool grounded = controller.enabled && controller.isGrounded;

        if (!crouching && grounded)
        {
            float measured = Mathf.Clamp(raw - ground, -0.15f, 0.15f);
            bias = calibrated ? Mathf.Lerp(bias, measured, 1f - Mathf.Exp(-3f * Time.deltaTime)) : measured;
            calibrated = true;
        }

        float need = ground + (calibrated ? bias : 0f) - raw;
        float target = crouching && controller.enabled && need > Tolerance ? Mathf.Min(need, 0.6f) : 0f;
        lift = Mathf.Lerp(lift, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
        if (lift < 0.002f && target <= 0f) lift = 0f;
        lastSet = basePosition + transform.parent.InverseTransformVector(Vector3.up * lift);
        transform.localPosition = lastSet;
    }

    static float Sole(Transform foot, Transform toes) =>
        toes != null ? Mathf.Min(foot.position.y, toes.position.y) : foot.position.y;

    void OnDisable()
    {
        if (hasBase) transform.localPosition = basePosition;
        hasBase = false;
        lift = 0f;
    }
}
