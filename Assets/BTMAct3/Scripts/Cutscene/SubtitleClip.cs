using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>Uma fala da cutscene.</summary>
[Serializable]
public sealed class SubtitleClip : PlayableAsset, ITimelineClipAsset
{
    [Tooltip("Quem fala (fica em dourado). Vazio = narração. Use \"Elisa (diário)\" para as frases do diário.")]
    public string speaker = "";
    [TextArea(2, 5)] public string text = "";
    [Tooltip("Ator que está falando: a boca dele mexe durante a legenda (vazio = ninguém, ex.: narração).")]
    public ExposedReference<CutsceneActor> falante;
    [Tooltip("Tempo de entrada e saída da legenda (segundos).")]
    public float fadeSeconds = 0.25f;

    /// <summary>Duração sugerida: proporcional ao tamanho da fala, nunca menos de 2,5 s.</summary>
    public static double RecommendedSeconds(string text) =>
        Math.Max(2.5, 1.4 + (text ?? "").Length * 0.06);

    public override double duration => RecommendedSeconds(text);

    public ClipCaps clipCaps => ClipCaps.None;

    public string DisplayName
    {
        get
        {
            string t = (text ?? "").Replace('\n', ' ');
            if (t.Length > 40) t = t.Substring(0, 40) + "…";
            return string.IsNullOrEmpty(speaker) ? t : speaker + ": " + t;
        }
    }

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<SubtitleBehaviour>.Create(graph);
        SubtitleBehaviour b = playable.GetBehaviour();
        b.speaker = speaker;
        b.text = text;
        b.fadeSeconds = fadeSeconds;
        b.falante = falante.Resolve(graph.GetResolver());
        return playable;
    }
}

[Serializable]
public sealed class SubtitleBehaviour : PlayableBehaviour
{
    public string speaker;
    public string text;
    public float fadeSeconds;
    public CutsceneActor falante;
}
