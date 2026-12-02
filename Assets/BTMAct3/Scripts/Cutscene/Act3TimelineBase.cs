using System.Linq;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Base das trilhas do Ato 3. O mixer recebe a lista de clips da trilha e decide o estado
/// pelo tempo da Timeline. Assim, entre um clip e outro, o último clip "segura" a pose
/// (o personagem fica onde parou, a câmera fica no último plano).
/// </summary>
public abstract class Act3TrackBase : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        ScriptPlayable<Act3ClipMixer> mixer = ScriptPlayable<Act3ClipMixer>.Create(graph, inputCount);
        Act3ClipMixer behaviour = mixer.GetBehaviour();
        behaviour.clips = GetClips().OrderBy(c => c.start).ToArray();
        behaviour.track = this;
        return mixer;
    }

    /// <summary>Chamado a cada quadro com o objeto ligado à trilha.</summary>
    public abstract void Evaluate(Act3ClipMixer mixer, object binding, double time);

    /// <summary>Chamado quando a Timeline para (limpar legenda, etc.).</summary>
    public virtual void Stop(object binding) { }
}

/// <summary>Clip base: não cria nada no grafo, os dados ficam no próprio asset.</summary>
public abstract class Act3ClipBase : PlayableAsset, ITimelineClipAsset
{
    public ClipCaps clipCaps => ClipCaps.None;
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
}

public sealed class Act3ClipMixer : PlayableBehaviour
{
    public TimelineClip[] clips = new TimelineClip[0];
    public Act3TrackBase track;
    public IExposedPropertyTable Resolver;
    object lastBinding;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        if (track == null || playerData == null)
            return;
        Resolver = playable.GetGraph().GetResolver();
        PlayableDirector director = Resolver as PlayableDirector;
        double time = director != null ? director.time : playable.GetTime();
        lastBinding = playerData;
        track.Evaluate(this, playerData, time);
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        if (track != null && lastBinding != null)
            track.Stop(lastBinding);
    }

    /// <summary>Índice do clip que vale no tempo: o último que já começou (ou o primeiro, antes de todos).</summary>
    public int Current(double time)
    {
        int index = clips.Length > 0 ? 0 : -1;
        for (int i = 0; i < clips.Length; i++)
            if (clips[i].start <= time)
                index = i;
        return index;
    }

    /// <summary>Progresso 0..1 do clip no tempo dado.</summary>
    public static float Progress(TimelineClip clip, double time) =>
        clip.duration <= 0.0001 ? 1f : Mathf.Clamp01((float)((time - clip.start) / clip.duration));

    public T Resolve<T>(ExposedReference<T> reference) where T : Object =>
        Resolver != null ? reference.Resolve(Resolver) : null;
}
