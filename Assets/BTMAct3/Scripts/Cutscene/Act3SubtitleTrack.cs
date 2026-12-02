using System;
using UnityEngine;
using UnityEngine.Timeline;

/// <summary>Clip de legenda: personagem (vazio = narração) e fala. Edite direto no Inspector do clip.</summary>
[Serializable]
public sealed class Act3SubtitleClip : Act3ClipBase
{
    [Tooltip("Quem fala. Vazio = narração (itálico).")]
    public string speaker = "";
    [TextArea(2, 5)] public string text = "";
}

[TrackColor(0.91f, 0.79f, 0.55f)]
[TrackClipType(typeof(Act3SubtitleClip))]
[TrackBindingType(typeof(Act3CutsceneUI))]
public sealed class Act3SubtitleTrack : Act3TrackBase
{
    const float FadeSeconds = 0.25f;

    public override void Evaluate(Act3ClipMixer mixer, object binding, double time)
    {
        Act3CutsceneUI ui = binding as Act3CutsceneUI;
        if (ui == null)
            return;
        foreach (TimelineClip clip in mixer.clips)
        {
            if (time < clip.start || time > clip.end)
                continue;
            Act3SubtitleClip data = clip.asset as Act3SubtitleClip;
            if (data == null)
                continue;
            float edge = (float)Math.Min(time - clip.start, clip.end - time) / FadeSeconds;
            ui.SetSubtitle(data.speaker, data.text, Mathf.Clamp01(edge));
            return;
        }
        ui.SetSubtitle("", "", 0f);
    }

    public override void Stop(object binding)
    {
        Act3CutsceneUI ui = binding as Act3CutsceneUI;
        if (ui != null)
            ui.SetSubtitle("", "", 0f);
    }
}
