using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>Trilha "Olhar": ligue a um CutsceneActor. Sem clip ativo, o ator volta a olhar para a frente.</summary>
[Serializable]
[TrackColor(0.55f, 0.85f, 0.55f)]
[TrackClipType(typeof(ActorLookClip))]
[TrackBindingType(typeof(CutsceneActor))]
public sealed class ActorLookTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (TimelineClip clip in GetClips())
            if (clip.asset is ActorLookClip && clip.displayName == nameof(ActorLookClip))
                clip.displayName = "Olhar";
        return ScriptPlayable<ActorLookMixer>.Create(graph, inputCount);
    }
}

public sealed class ActorLookMixer : PlayableBehaviour
{
    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        var actor = playerData as CutsceneActor;
        if (actor == null)
            return;
        Transform best = null;
        float bestWeight = 0f;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            float w = playable.GetInputWeight(i);
            if (w <= 0f)
                continue;
            ActorLookBehaviour b = ((ScriptPlayable<ActorLookBehaviour>)playable.GetInput(i)).GetBehaviour();
            if (b.alvo != null && w * b.peso > bestWeight)
            {
                bestWeight = w * b.peso;
                best = b.alvo;
            }
        }
        actor.SetLook(best, bestWeight);
    }

    public override void OnPlayableDestroy(Playable playable) { }
}
