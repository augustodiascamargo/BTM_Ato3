using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// Personagem da cutscene. A trilha de ator (Act3ActorTrack) diz onde ele está, a velocidade,
/// qual animação extra tocar e para onde olhar. Aqui isso vira animação:
/// parado/andar (Kevin Iglesias) + animação extra por cima + cabeça virando para o alvo.
/// No Editor (prévia da Timeline) só a posição e a rotação são aplicadas.
/// </summary>
public sealed class Act3Actor : MonoBehaviour
{
    [SerializeField] AnimationClip idleClip;
    [SerializeField] AnimationClip walkClip;
    [Tooltip("Velocidade (m/s) em que a animação de andar não escorrega.")]
    [SerializeField] float walkClipSpeed = 1.3f;
    [Tooltip("Limite do giro da cabeça (graus).")]
    [SerializeField] float maxHeadAngle = 65f;

    Animator animator;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClipPlayable idlePlayable, walkPlayable, actionPlayable;
    AnimationClip currentAction;

    float targetSpeed, walkWeight, actionWeight;
    Transform lookTarget;
    float lookWanted, lookShown;
    Vector3 lastLookPoint;

    public Animator Animator => animator != null ? animator : (animator = GetComponentInChildren<Animator>());

    void Start()
    {
        if (!Application.isPlaying || Animator == null || idleClip == null)
            return;
        animator.runtimeAnimatorController = null; // o grafo abaixo assume o Animator
        animator.applyRootMotion = false;

        graph = PlayableGraph.Create(name + "_Cutscene");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Ator", animator);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        output.SetSourcePlayable(mixer);

        idlePlayable = AnimationClipPlayable.Create(graph, idleClip);
        graph.Connect(idlePlayable, 0, mixer, 0);
        if (walkClip != null)
        {
            walkPlayable = AnimationClipPlayable.Create(graph, walkClip);
            graph.Connect(walkPlayable, 0, mixer, 1);
        }
        mixer.SetInputWeight(0, 1f);
        graph.Play();
    }

    void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }

    /// <summary>Chamado pela trilha de ator a cada quadro.</summary>
    public void ApplyPose(Vector3 position, Quaternion rotation, float speed, AnimationClip action, float actionTime,
        float weight, Transform look, float lookWeight)
    {
        transform.SetPositionAndRotation(position, rotation);
        targetSpeed = speed;
        lookTarget = look;
        lookWanted = look != null ? lookWeight : 0f;
        if (!graph.IsValid())
            return;

        if (action != currentAction)
        {
            if (actionPlayable.IsValid())
            {
                graph.Disconnect(mixer, 2);
                actionPlayable.Destroy();
            }
            currentAction = action;
            if (action != null)
            {
                actionPlayable = AnimationClipPlayable.Create(graph, action);
                actionPlayable.SetSpeed(0.0);
                graph.Connect(actionPlayable, 0, mixer, 2);
            }
        }
        if (actionPlayable.IsValid())
            actionPlayable.SetTime(actionTime);
        actionWeight = action != null ? Mathf.Clamp01(weight) : 0f;
    }

    void Update()
    {
        if (!graph.IsValid())
            return;
        bool walking = targetSpeed > 0.05f && walkPlayable.IsValid();
        walkWeight = Mathf.MoveTowards(walkWeight, walking ? 1f : 0f, Time.deltaTime * 5f);
        if (walkPlayable.IsValid() && walking)
            walkPlayable.SetSpeed(Mathf.Clamp(targetSpeed / Mathf.Max(0.1f, walkClipSpeed), 0.6f, 1.8f));

        float rest = 1f - actionWeight;
        mixer.SetInputWeight(0, rest * (1f - walkWeight));
        mixer.SetInputWeight(1, walkPlayable.IsValid() ? rest * walkWeight : 0f);
        mixer.SetInputWeight(2, actionPlayable.IsValid() ? actionWeight : 0f);
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || Animator == null || !animator.isHuman)
            return;
        lookShown = Mathf.MoveTowards(lookShown, lookWanted, Time.deltaTime * 1.5f);
        if (lookTarget != null)
            lastLookPoint = LookPoint(lookTarget);
        if (lookShown <= 0.001f)
            return;

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        if (head == null)
            return;
        Vector3 wanted = lastLookPoint - head.position;
        if (wanted.sqrMagnitude < 0.01f)
            return;

        // Diferença entre "para onde o corpo aponta" e "para onde quer olhar", limitada.
        Quaternion delta = Quaternion.FromToRotation(transform.forward, wanted.normalized);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        if (float.IsNaN(axis.x) || Mathf.Abs(angle) < 0.01f)
            return;
        angle = Mathf.Clamp(angle, -maxHeadAngle, maxHeadAngle) * Mathf.SmoothStep(0f, 1f, lookShown);
        Quaternion turn = Quaternion.AngleAxis(angle, axis);
        if (neck != null)
        {
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.4f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.6f) * head.rotation;
        }
        else
            head.rotation = turn * head.rotation;
    }

    static Vector3 LookPoint(Transform target)
    {
        Act3Actor other = target.GetComponent<Act3Actor>();
        if (other != null && other.Animator != null && other.Animator.isHuman)
        {
            Transform head = other.Animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
                return head.position + Vector3.up * 0.05f;
        }
        return target.position;
    }
}
