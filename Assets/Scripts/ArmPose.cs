using UnityEngine;

/// <summary>
/// IK de braço aplicado direto nos ossos, depois da animação (chame no LateUpdate).
/// O IK do Animator não funciona no rig do jogador (há um segundo Animator no modelo filho),
/// então a defesa e o segurar objeto usam este solver de dois ossos.
/// </summary>
public static class ArmPose
{
    public enum Side { Left, Right }

    /// <summary>Comprimento do braço (ombro → cotovelo → pulso), em metros do mundo.</summary>
    public static float Length(Animator animator)
    {
        Transform upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (upper == null || lower == null || hand == null)
            return 0f;
        return Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position);
    }

    /// <summary>
    /// Leva o pulso até <paramref name="target"/> dobrando o cotovelo na direção de <paramref name="bendHint"/>.
    /// maxReach limita a distância ombro→pulso (fração do braço) para o cotovelo não esticar.
    /// Depois endireita o pulso e gira a mão para a linha indicador→mínimo apontar para <paramref name="knuckleLine"/>
    /// (Vector3.zero mantém o giro da animação).
    /// </summary>
    public static void Solve(Animator animator, Side side, Vector3 target, Vector3 bendHint,
        Vector3 knuckleLine, float weight, float maxReach = 0.999f)
    {
        if (weight <= 0.001f)
            return;
        bool left = side == Side.Left;
        Transform upper = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform lower = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        if (upper == null || lower == null || hand == null)
            return;

        float a = Vector3.Distance(upper.position, lower.position);
        float b = Vector3.Distance(lower.position, hand.position);
        Vector3 shoulder = upper.position;
        Vector3 toTarget = target - shoulder;
        float d = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.001f, (a + b) * maxReach);
        Vector3 direction = toTarget.sqrMagnitude > 1e-8f ? toTarget.normalized : Vector3.forward;

        // Cotovelo pela lei dos cossenos, no plano que contém a direção de dobra.
        float shoulderAngle = Mathf.Acos(Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f));
        Vector3 bend = Vector3.ProjectOnPlane(bendHint, direction);
        if (bend.sqrMagnitude < 1e-8f)
            bend = Vector3.ProjectOnPlane(Vector3.down, direction);
        bend.Normalize();
        Vector3 elbow = shoulder + (direction * Mathf.Cos(shoulderAngle) + bend * Mathf.Sin(shoulderAngle)) * a;

        Quaternion upperTarget = Quaternion.FromToRotation(lower.position - upper.position, elbow - shoulder) * upper.rotation;
        upper.rotation = Quaternion.Slerp(upper.rotation, upperTarget, weight);

        Vector3 handGoal = shoulder + direction * d;
        Quaternion lowerTarget = Quaternion.FromToRotation(hand.position - lower.position, handGoal - lower.position) * lower.rotation;
        lower.rotation = Quaternion.Slerp(lower.rotation, lowerTarget, weight);

        // Pulso reto: a mão continua a linha do antebraço.
        Transform index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
        Transform little = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        if (index == null || little == null)
            return;
        Vector3 forearm = (hand.position - lower.position).normalized;
        Vector3 knuckles = (index.position + little.position) * 0.5f;
        Quaternion straighten = Quaternion.FromToRotation(knuckles - hand.position, forearm);
        Quaternion handTarget = straighten * hand.rotation;

        if (knuckleLine.sqrMagnitude > 1e-6f)
        {
            Vector3 from = Vector3.ProjectOnPlane(straighten * (little.position - index.position), forearm);
            Vector3 to = Vector3.ProjectOnPlane(knuckleLine, forearm);
            if (from.sqrMagnitude > 1e-6f && to.sqrMagnitude > 1e-6f)
                handTarget = Quaternion.AngleAxis(Vector3.SignedAngle(from, to, forearm), forearm) * handTarget;
        }
        hand.rotation = Quaternion.Slerp(hand.rotation, handTarget, weight);
    }
}
