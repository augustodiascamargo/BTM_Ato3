using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>Trilha de Fade: ligue ao CutsceneUI. Os clips escurecem/clareiam a tela no meio da cutscene.</summary>
[Serializable]
[TrackColor(0.2f, 0.2f, 0.2f)]
[TrackClipType(typeof(FadeClip))]
[TrackBindingType(typeof(CutsceneUI))]
public sealed class FadeTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (TimelineClip clip in GetClips())
            if (clip.asset is FadeClip && clip.displayName == nameof(FadeClip))
                clip.displayName = "Fade";
        return ScriptPlayable<FadeMixer>.Create(graph, inputCount);
    }
}

public sealed class FadeMixer : PlayableBehaviour
{
    CutsceneUI ui;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        ui = playerData as CutsceneUI;
        if (ui == null)
            return;
        float alpha = 0f;
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            if (playable.GetInputWeight(i) <= 0f)
                continue;
            var input = (ScriptPlayable<FadeBehaviour>)playable.GetInput(i);
            float t = (float)(input.GetTime() / Math.Max(0.01, input.GetDuration()));
            alpha = Mathf.Max(alpha, input.GetBehaviour().Alpha(Mathf.Clamp01(t)));
        }
        ui.TimelineFade = alpha;
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (ui != null)
            ui.TimelineFade = 0f;
    }
}
