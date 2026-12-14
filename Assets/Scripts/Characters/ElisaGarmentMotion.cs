using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class ElisaGarmentMotion : MonoBehaviour
{
    Animator animator;
    SkinnedMeshRenderer skin;
    Transform dress;
    Quaternion upright, localRest;
    int crouchShape = -1, strideShape = -1, spreadShape = -1, poolShape = -1;
    Transform[] legJoints;
    int coveredLegs = -1;
    MaterialPropertyBlock coverage;
    float crouch;
    float standingDressHeight;
    Vector3 lastRoot;
    Vector2 swing, swingSpeed;
    bool tracking;
    Quaternion heldRotation;
    bool held;

    void Awake()
    {
        animator = GetComponentInParent<Animator>();
        skin = GetComponentInChildren<SkinnedMeshRenderer>();
        foreach (var t in GetComponentsInChildren<Transform>())
            if (t.name == "DressRoot")
                dress = t;
        if (dress == null || skin == null || animator == null)
        {
            enabled = false;
            return;
        }

        if (GetComponentInParent<CharacterController>() != null)
            BTMSkirtClearance.Ensure(gameObject);
        upright = Quaternion.Inverse(animator.transform.rotation) * dress.rotation;
        localRest = dress.localRotation;
        standingDressHeight = animator.transform.InverseTransformPoint(dress.position).y;
        var materials = skin.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
            if (materials[i] != null && materials[i].name == "Elisa_coveredLegs")
                coveredLegs = i;
        coverage = new MaterialPropertyBlock();
        legJoints = new[]
        {
            animator.GetBoneTransform(HumanBodyBones.LeftFoot),
            animator.GetBoneTransform(HumanBodyBones.RightFoot),
            animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
            animator.GetBoneTransform(HumanBodyBones.RightLowerLeg)
        };
        for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
        {
            string name = skin.sharedMesh.GetBlendShapeName(i);
            if (name.Contains("CrouchDress"))
                crouchShape = i;
            if (name.Contains("StrideDress"))
                strideShape = i;
            if (name.Contains("SpreadDress"))
                spreadShape = i;
            if (name.Contains("CrouchPool"))
                poolShape = i;
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            if (held) dress.rotation = heldRotation;
            return;
        }
        bool dead = animator.GetBool("IsDead");
        crouch = Mathf.MoveTowards(crouch, !dead && animator.GetBool("IsCrouching") ? 1 : 0, Time.deltaTime * 6);
        Quaternion animated = dress.parent.rotation * localRest;
        Quaternion rest = animator.transform.rotation * upright;
        Quaternion delta = animated * Quaternion.Inverse(rest);
        Vector3 axis = animator.transform.up;
        Vector3 projected = axis * Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), axis);
        Quaternion twist = new Quaternion(projected.x, projected.y, projected.z, delta.w);
        float magnitude = Mathf.Sqrt(Quaternion.Dot(twist, twist));
        twist = magnitude > .0001f
            ? new Quaternion(twist.x / magnitude, twist.y / magnitude, twist.z / magnitude, twist.w / magnitude)
            : Quaternion.identity;
        Vector3 root = animator.transform.position;
        Vector3 velocity = tracking ? (root - lastRoot) / dt : Vector3.zero;
        lastRoot = root;
        tracking = true;
        if (velocity.sqrMagnitude > 100f) velocity = Vector3.zero;
        Vector3 local = animator.transform.InverseTransformDirection(velocity);
        float speed = new Vector2(local.x, local.z).magnitude;
        Vector2 target = new Vector2(Mathf.Clamp(local.x * 1.2f, -3.5f, 3.5f), Mathf.Clamp(local.z * 1.6f, -5f, 7f)) * (1 - crouch);
        if (legJoints[0] != null && legJoints[1] != null)
        {
            float step = animator.transform.InverseTransformPoint(legJoints[0].position).z -
                         animator.transform.InverseTransformPoint(legJoints[1].position).z;
            target.x += Mathf.Clamp(step * 6f, -2.5f, 2.5f) * Mathf.Clamp01(speed / 2.5f) * (1 - crouch);
        }
        if (dead) target = Vector2.zero;
        swingSpeed += ((target - swing) * 90f - swingSpeed * 11f) * Mathf.Min(dt, .05f);
        swing += swingSpeed * Mathf.Min(dt, .05f);
        swing = new Vector2(Mathf.Clamp(swing.x, -5f, 5f), Mathf.Clamp(swing.y, -7f, 9f));
        Quaternion sway = Quaternion.AngleAxis(swing.y, animator.transform.right) *
                          Quaternion.AngleAxis(-swing.x, animator.transform.forward);
        dress.rotation = dead ? animated : sway * twist * rest;
        heldRotation = dress.rotation;
        held = true;
        float drop = standingDressHeight - animator.transform.InverseTransformPoint(dress.position).y;
        if (crouchShape >= 0)
        {
            float correction = !dead ? Mathf.Clamp01(drop / .75f) : 0;
            skin.SetBlendShapeWeight(crouchShape, correction * 100);
        }
        if (poolShape >= 0)
        {
            float depth = Mathf.Clamp01((drop - .12f) / .5f);
            float pooling = depth * depth * (3 - 2 * depth);
            skin.SetBlendShapeWeight(poolShape, dead ? 0 : pooling * crouch * 100);
        }
        float stride = 0, spread = 0;
        foreach (var joint in legJoints)
        {
            if (joint == null)
                continue;
            Vector3 position = animator.transform.InverseTransformPoint(joint.position);
            stride = Mathf.Max(stride, Mathf.Clamp01((Mathf.Abs(position.z) - .08f) / .42f));
            spread = Mathf.Max(spread, Mathf.Clamp01((Mathf.Abs(position.x) - .12f) / .4f));
        }

        if (strideShape >= 0)
            skin.SetBlendShapeWeight(strideShape, dead ? 0 : stride * (1 - crouch) * 100);
        if (spreadShape >= 0)
            skin.SetBlendShapeWeight(spreadShape, dead ? 0 : spread * (1 - crouch) * 100);
        if (coveredLegs >= 0)
        {
            skin.GetPropertyBlock(coverage, coveredLegs);
            coverage.SetColor("_BaseColor", new Color(1, 1, 1, 1 - crouch));
            skin.SetPropertyBlock(coverage, coveredLegs);
        }
    }
}

