using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Trilha de legendas da Timeline. Ligue a trilha a um CutsceneUI da cena.
/// Cada clip é uma fala: personagem (vazio = narração) e texto, editáveis no Inspector do clip.
/// </summary>
[Serializable]
[TrackColor(0.91f, 0.79f, 0.55f)]
[TrackClipType(typeof(SubtitleClip))]
[TrackBindingType(typeof(CutsceneUI))]
public sealed class SubtitleTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (TimelineClip clip in GetClips())
            if (clip.asset is SubtitleClip subtitle)
                clip.displayName = subtitle.DisplayName;
        return ScriptPlayable<SubtitleMixer>.Create(graph, inputCount);
    }
}

/// <summary>Mostra a fala ativa no CutsceneUI, com entrada e saída suaves; sem fala ativa, apaga a legenda.</summary>
public sealed class SubtitleMixer : PlayableBehaviour
{
    CutsceneUI ui;
    CutsceneActor talking;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        ui = playerData as CutsceneUI;
        if (ui == null)
            return;

        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            if (playable.GetInputWeight(i) <= 0f)
                continue;
            var input = (ScriptPlayable<SubtitleBehaviour>)playable.GetInput(i);
            SubtitleBehaviour b = input.GetBehaviour();
            double t = input.GetTime(), d = input.GetDuration();
            float fade = Mathf.Max(0.01f, b.fadeSeconds);
            float alpha = Mathf.Clamp01(Mathf.Min((float)t / fade, (float)(d - t) / fade));
            ui.SetSubtitle(b.speaker, b.text, alpha);
            // Boca de quem fala: mexe durante a fala, para no último trecho (respiração antes da próxima).
            if (talking != null && talking != b.falante) talking.SetTalking(0f);
            talking = b.falante;
            if (talking != null) talking.SetTalking(t < d - 0.35 ? 1f : 0f);
            return;
        }
        ui.ClearSubtitle();
        if (talking != null) { talking.SetTalking(0f); talking = null; }
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (ui != null)
            ui.ClearSubtitle();
        if (talking != null)
            talking.SetTalking(0f);
    }
}
