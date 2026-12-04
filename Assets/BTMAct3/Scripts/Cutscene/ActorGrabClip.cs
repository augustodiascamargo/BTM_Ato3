using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Clip "Pegar objeto": o ator estende o braço (1,2 s), pega o Objeto, traz às duas mãos (1 s) e fica
/// segurando/lendo até o fim do clip. Com "Continuar segurando", continua depois do fim do clip;
/// sem, os braços voltam ao normal (o objeto continua preso na mão; esconda-o com uma trilha de Activation).
/// </summary>
[Serializable]
public sealed class ActorGrabClip : PlayableAsset, ITimelineClipAsset
{
    public ExposedReference<Transform> objeto;
    [Tooltip("Depois do clip, continua segurando/lendo.")]
    public bool continuarSegurando = true;

    public ClipCaps clipCaps => ClipCaps.None;
    public override double duration => 5.0;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<ActorGrabBehaviour>.Create(graph);
        ActorGrabBehaviour b = playable.GetBehaviour();
        b.objeto = objeto.Resolve(graph.GetResolver());
        b.continuarSegurando = continuarSegurando;
        return playable;
    }
}

[Serializable]
public sealed class ActorGrabBehaviour : PlayableBehaviour
{
    public Transform objeto;
    public bool continuarSegurando;
}
