using UnityEngine;

// Os golpes mantêm a animação dos braços, com uma postura mais fechada para o vestido.
[DefaultExecutionOrder(90)]
public sealed class ElisaCombatStance : MonoBehaviour
{
    static readonly string[] Attacks =
    {
        "AttackLeft",
        "AttackRight",
        "AttackTwoHands",
        "AttackPolearm",
        "AttackShield"
    };
    Animator animator;
    Transform hips;
    Transform[] legs;
    Quaternion[] standingRotations;
    Transform[] torso;
    Quaternion[] standingTorso;
    Transform[] upperArms, hands;
    Quaternion[] armRotations, wristRest;
    Transform neck;
    Transform head;
    Transform[] forearms;
    A1PlayerPickup pickup;
    Quaternion standingNeck, standingHead;
    float crouchBlend;
    // The retargeted second strike rotates Spine by over 80 degrees.
    // Bound each torso joint's motion to avoid wringing the waistband.
    static readonly float[] TorsoLimits = { 30f, 25f, 25f };
    Vector3 standingHips;
    bool hasStandingPose;
    float blend;

    void Awake()
    {
        animator = GetComponentInParent<Animator>();
        if (animator == null || !animator.isHuman)
        {
            enabled = false;
            return;
        }

        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        legs = new[]
        {
            animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
            animator.GetBoneTransform(HumanBodyBones.RightUpperLeg),
            animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
            animator.GetBoneTransform(HumanBodyBones.RightLowerLeg),
            animator.GetBoneTransform(HumanBodyBones.LeftFoot),
            animator.GetBoneTransform(HumanBodyBones.RightFoot)
        };
        standingRotations = new Quaternion[legs.Length];
        torso = new[] { hips, animator.GetBoneTransform(HumanBodyBones.Spine), animator.GetBoneTransform(HumanBodyBones.Chest) };
        standingTorso = new Quaternion[torso.Length];
        upperArms = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
        hands = new[] { animator.GetBoneTransform(HumanBodyBones.LeftHand), animator.GetBoneTransform(HumanBodyBones.RightHand) };
        armRotations = new Quaternion[2];
        // Bind pose expresses a supported wrist on this custom rig. Weapon
        // clips otherwise bend its unarticulated hands almost perpendicular.
        wristRest = new[] { hands[0].localRotation, hands[1].localRotation };
        neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        forearms = new[] { animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), animator.GetBoneTransform(HumanBodyBones.RightLowerArm) };
        pickup = animator.GetComponent<A1PlayerPickup>();
    }

    void LateUpdate()
    {
        var state = animator.GetCurrentAnimatorStateInfo(0);
        bool airborne = animator.GetBool("IsJumping"), crouching = animator.GetBool("IsCrouching"), dead = animator.GetBool("IsDead");
        if (!hasStandingPose && state.IsName("Base Layer.Movement") && !airborne && !crouching && animator.GetFloat("Speed") < .05f)
        {
            standingHips = hips.localPosition;
            for (int i = 0; i < legs.Length; i++)
                standingRotations[i] = legs[i].localRotation;
            for (int i = 0; i < torso.Length; i++)
                if (torso[i] != null)
                    standingTorso[i] = torso[i].localRotation;
            standingNeck = neck != null ? neck.localRotation : Quaternion.identity;
            standingHead = head.localRotation;
            hasStandingPose = true;
        }

        bool attacking = false;
        var next = animator.GetNextAnimatorStateInfo(0);
        foreach (string attack in Attacks)
            attacking |= state.IsName("Base Layer." + attack)
                || (animator.IsInTransition(0) && next.IsName("Base Layer." + attack));
        // A restrição só atua nos ataques e na sua breve saída.
        if (dead || airborne || crouching)
        {
            blend = 0;
            if (dead || airborne)
            {
                crouchBlend = 0;
                return;
            }
        }

        crouchBlend = Mathf.MoveTowards(crouchBlend, crouching ? 1 : 0, Time.deltaTime * 6);
        if (crouchBlend > 0 && !attacking && hasStandingPose)
        {
            ApplyCrouchPose();
            return;
        }

        blend = Mathf.MoveTowards(blend, attacking && hasStandingPose ? 1f : 0, Time.deltaTime * 10);
        if (blend <= 0 || !hasStandingPose)
            return;
        for (int i = 0; i < upperArms.Length; i++)
            armRotations[i] = upperArms[i].rotation;
        Quaternion neckRotation = neck != null ? neck.rotation : Quaternion.identity;
        hips.localPosition = Vector3.Lerp(hips.localPosition, standingHips, blend * .95f);
        for (int i = 0; i < legs.Length; i++)
            legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, standingRotations[i], blend * .95f);
        for (int i = 0; i < torso.Length; i++)
        {
            if (torso[i] == null) continue;
            Quaternion animated = torso[i].localRotation;
            Quaternion limited = Quaternion.RotateTowards(standingTorso[i], animated, TorsoLimits[i]);
            torso[i].localRotation = Quaternion.Slerp(animated, limited, blend);
        }
        for (int i = 0; i < upperArms.Length; i++)
        {
            // Restore the clip's world-space arm direction after changing its
            // parent chain. Local rotations alone would turn the whole strike.
            upperArms[i].rotation = armRotations[i];
            Quaternion animated = hands[i].localRotation;
            Quaternion supported = Quaternion.RotateTowards(wristRest[i], animated, 20f);
            hands[i].localRotation = Quaternion.Slerp(animated, supported, blend);
        }
        if (neck != null)
            neck.rotation = neckRotation;
    }

    void ApplyCrouchPose()
    {
        float headHeight = Vector3.Dot(head.position, animator.transform.up);
        Vector3 leftTarget = hands[0].position, rightTarget = hands[1].position;
        Vector3 leftElbow = forearms[0].position, rightElbow = forearms[1].position;
        Quaternion leftWrist = hands[0].rotation, rightWrist = hands[1].rotation;
        for (int i = 0; i < upperArms.Length; i++)
            armRotations[i] = upperArms[i].rotation;
        // Keep some forward lean, while avoiding the folded torso and downward
        // gaze of the stock crouch on Elisa's proportions.
        for (int i = 0; i < torso.Length; i++)
            if (torso[i] != null)
                torso[i].localRotation = Quaternion.Slerp(torso[i].localRotation,
                    Quaternion.RotateTowards(standingTorso[i], torso[i].localRotation, i == 0 ? 25f : 15f), crouchBlend);
        if (neck != null)
            neck.localRotation = Quaternion.Slerp(neck.localRotation,
                Quaternion.RotateTowards(standingNeck, neck.localRotation, 15f), crouchBlend);
        head.localRotation = Quaternion.Slerp(head.localRotation,
            Quaternion.RotateTowards(standingHead, head.localRotation, 15f), crouchBlend);
        // Straightening the torso must not lift her head out of the crouch
        // collider. Lower the pelvis by the exact height gained instead.
        hips.position += animator.transform.up * (headHeight - Vector3.Dot(head.position, animator.transform.up));
        for (int i = 0; i < upperArms.Length; i++)
            upperArms[i].rotation = armRotations[i];
        if (pickup != null && pickup.HasCarryPose)
        {
            KeepHandTarget(0, leftTarget, leftElbow, leftWrist);
            KeepHandTarget(1, rightTarget, rightElbow, rightWrist);
        }
    }

    void KeepHandTarget(int side, Vector3 target, Vector3 elbowHint, Quaternion wrist)
    {
        Transform upper = upperArms[side], lower = forearms[side], hand = hands[side];
        float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, hand.position);
        Vector3 direction = target - upper.position;
        float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(a - b) + .001f, (a + b) * .97f);
        direction.Normalize();
        Vector3 pole = Vector3.ProjectOnPlane(elbowHint - upper.position, direction);
        if (pole.sqrMagnitude < .000001f)
            pole = Vector3.ProjectOnPlane(animator.transform.right * (side == 0 ? -1 : 1), direction);
        float along = (a * a - b * b + distance * distance) / (2 * distance);
        Vector3 elbow = upper.position + direction * along + pole.normalized * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        Vector3 reachable = upper.position + direction * distance;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, reachable - lower.position) * lower.rotation;
        hand.rotation = wrist;
    }
}
