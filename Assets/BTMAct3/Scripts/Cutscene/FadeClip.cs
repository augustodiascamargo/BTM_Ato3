using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Clip de fade para preto no meio da cutscene (ex.: "dias depois").
/// "Escurecer e clarear" escurece até o meio do clip e clareia até o fim.
/// </summary>
[Serializable]
public sealed class FadeClip : PlayableAsset, ITimelineClipAsset
{
    public enum Tipo { EscurecerEClarear, Escurecer, Clarear }

    public Tipo tipo = Tipo.EscurecerEClarear;
    [Tooltip("Fração do clip que fica totalmente preta (só no \"Escurecer e clarear\").")]
    [Range(0f, 0.8f)] public float tempoNoPreto = 0.3f;

    public ClipCaps clipCaps => ClipCaps.None;

    public override double duration => 2.0;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<FadeBehaviour>.Create(graph);
        FadeBehaviour b = playable.GetBehaviour();
        b.tipo = tipo;
        b.tempoNoPreto = tempoNoPreto;
        return playable;
    }
}

[Serializable]
public sealed class FadeBehaviour : PlayableBehaviour
{
    public FadeClip.Tipo tipo;
    public float tempoNoPreto;

    /// <summary>Preto (0 a 1) no ponto t (0 a 1) do clip.</summary>
    public float Alpha(float t)
    {
        switch (tipo)
        {
            case FadeClip.Tipo.Escurecer: return Mathf.SmoothStep(0f, 1f, t);
            case FadeClip.Tipo.Clarear: return Mathf.SmoothStep(1f, 0f, t);
            default:
                float ramp = Mathf.Max(0.01f, (1f - tempoNoPreto) * 0.5f);
                if (t < ramp) return Mathf.SmoothStep(0f, 1f, t / ramp);
                if (t > 1f - ramp) return Mathf.SmoothStep(1f, 0f, (t - (1f - ramp)) / ramp);
                return 1f;
        }
    }
}
