using UnityEngine;

// A saia usa poses corretivas; não há simulação de tecido.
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

        // Jogadora: barris e caixotes não entram na saia (a cápsula é mais fina que o vestido).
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
        bool dead = animator.GetBool("IsDead");
        crouch = Mathf.MoveTowards(crouch, !dead && animator.GetBool("IsCrouching") ? 1 : 0, Time.deltaTime * 6);
        // Keep the skirt vertical without locking its heading. Cancelling the
        // hip's yaw twisted the skirt against the waist during combo attacks.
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
        dress.rotation = dead ? animated : twist * rest;
        float drop = standingDressHeight - animator.transform.InverseTransformPoint(dress.position).y;
        if (crouchShape >= 0)
        {
            // Match the vertical compression to the actual animated pelvis,
            // including walking/running hip bob, crouch walking and standing up.
            float correction = !dead ? Mathf.Clamp01(drop / .75f) : 0;
            skin.SetBlendShapeWeight(crouchShape, correction * 100);
        }
        if (poolShape >= 0)
        {
            // Pool only during a real crouch. Small hip bobs while walking
            // need ground clearance, without opening the skirt into a fan.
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

