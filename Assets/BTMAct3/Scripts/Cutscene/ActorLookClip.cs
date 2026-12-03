using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Clip "Olhar": durante o clip o ator vira a cabeça para o Alvo (outro personagem olha para a cabeça dele).
/// Use as bordas do clip (ease in/out da Timeline) para o olhar entrar e sair devagar.
/// </summary>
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
