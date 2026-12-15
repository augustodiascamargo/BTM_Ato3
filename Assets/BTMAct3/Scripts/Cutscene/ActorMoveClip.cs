using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
public sealed class ActorMoveClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("De onde sai. Vazio = de onde o ator estiver quando o clip começar.")]
    public ExposedReference<Transform> origem;
    [Tooltip("Para onde vai.")]
    public ExposedReference<Transform> destino;
    [Tooltip("Opcional: para quem/onde o ator vira ao chegar.")]
    public ExposedReference<Transform> olharNoFim;
    [Tooltip("Valor do parâmetro Speed enquanto anda (anima o andar nos controllers de parado/andar).")]
    public float velocidadeAnimacao = 1f;
    [Tooltip("Fração do clip para acelerar no começo e frear no fim.")]
    [Range(0f, 0.5f)] public float suavizar = 0.15f;

    public ClipCaps clipCaps => ClipCaps.None;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<ActorMoveBehaviour>.Create(graph);
        ActorMoveBehaviour b = playable.GetBehaviour();
        IExposedPropertyTable resolver = graph.GetResolver();
        b.origem = origem.Resolve(resolver);
        b.destino = destino.Resolve(resolver);
        b.olharNoFim = olharNoFim.Resolve(resolver);
        b.velocidadeAnimacao = velocidadeAnimacao;
        b.suavizar = suavizar;
        return playable;
    }
}

[Serializable]
public sealed class ActorMoveBehaviour : PlayableBehaviour
{
    public Transform origem, destino, olharNoFim;
    public float velocidadeAnimacao, suavizar;

    [NonSerialized] public bool hasStart;
    [NonSerialized] public Vector3 startPosition;
    [NonSerialized] public Quaternion startRotation;

    public float Progress(float t)
    {
        float e = Mathf.Clamp(suavizar, 0.0001f, 0.5f);
        float vmax = 1f / (1f - e);
        if (t < e) return 0.5f * vmax * t * t / e;
        if (t > 1f - e) { float r = 1f - t; return 1f - 0.5f * vmax * r * r / e; }
        return 0.5f * vmax * e + vmax * (t - e);
    }
}
