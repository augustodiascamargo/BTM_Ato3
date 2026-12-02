using System;
using UnityEngine;
using UnityEngine.Timeline;

/// <summary>Fade de/para o preto. 1 = tela preta, 0 = imagem limpa. Depois do clip, o valor final fica.</summary>
[Serializable]
public sealed class Act3FadeClip : Act3ClipBase
{
    [Range(0f, 1f)] public float from = 1f;
    [Range(0f, 1f)] public float to = 0f;
}

[TrackColor(0.15f, 0.15f, 0.15f)]
[TrackClipType(typeof(Act3FadeClip))]
[TrackBindingType(typeof(Act3CutsceneUI))]
public sealed class Act3FadeTrack : Act3TrackBase
{
    public override void Evaluate(Act3ClipMixer mixer, object binding, double time)
    {
        Act3CutsceneUI ui = binding as Act3CutsceneUI;
        int index = mixer.Current(time);
        if (ui == null || index < 0)
            return;
        TimelineClip clip = mixer.clips[index];
        Act3FadeClip data = clip.asset as Act3FadeClip;
        if (data == null)
            return;
        float u = time < clip.start ? 0f : Act3ClipMixer.Progress(clip, time);
        ui.SetFade(Mathf.Lerp(data.from, data.to, Mathf.SmoothStep(0f, 1f, u)));
    }
}
