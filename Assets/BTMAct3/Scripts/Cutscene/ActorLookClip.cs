using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
public sealed class ActorLookClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("Para quem/onde olhar.")]
    public ExposedReference<Transform> alvo;
    [Range(0f, 1f)] public float peso = 1f;

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<ActorLookBehaviour>.Create(graph);
        ActorLookBehaviour b = playable.GetBehaviour();
        b.alvo = alvo.Resolve(graph.GetResolver());
        b.peso = peso;
        return playable;
    }
}

[Serializable]
public sealed class ActorLookBehaviour : PlayableBehaviour
{
    public Transform alvo;
    public float peso;
}
