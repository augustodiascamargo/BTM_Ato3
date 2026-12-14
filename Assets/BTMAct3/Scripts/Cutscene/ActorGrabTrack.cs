using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
[TrackColor(0.85f, 0.6f, 0.35f)]
[TrackClipType(typeof(ActorGrabClip))]
[TrackBindingType(typeof(CutsceneActor))]
public sealed class ActorGrabTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (TimelineClip clip in GetClips())
            if (clip.asset is ActorGrabClip && clip.displayName == nameof(ActorGrabClip))
                clip.displayName = "Pegar";
        return ScriptPlayable<ActorGrabMixer>.Create(graph, inputCount);
    }
}

public sealed class ActorGrabMixer : PlayableBehaviour
{
    public const float ReachSeconds = 1.2f, BringSeconds = 1.0f;

    public static float Phase(float t)
    {
        if (t < ReachSeconds) return 0.4f * t / ReachSeconds;
        if (t < ReachSeconds + BringSeconds) return 0.4f + 0.3f * (t - ReachSeconds) / BringSeconds;
        return 1f;
    }

    Transform lastObject;
    bool keep;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        var actor = playerData as CutsceneActor;
        if (actor == null)
            return;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            if (playable.GetInputWeight(i) <= 0f)
                continue;
            var input = (ScriptPlayable<ActorGrabBehaviour>)playable.GetInput(i);
            ActorGrabBehaviour b = input.GetBehaviour();
            if (b.objeto == null)
                continue;
            actor.SetGrab(b.objeto, Phase((float)input.GetTime()));
            lastObject = b.objeto;
            keep = b.continuarSegurando;
            return;
        }
        actor.SetGrab(lastObject, keep && lastObject != null ? 1f : -1f);
    }
}
