using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Trilha "Mover ator": ligue a um CutsceneActor. Cada clip anda de um ponto a outro.
/// Fora dos clips o ator fica parado onde está (Speed = 0).
/// </summary>
[Serializable]
[TrackColor(0.35f, 0.65f, 0.95f)]
[TrackClipType(typeof(ActorMoveClip))]
[TrackBindingType(typeof(CutsceneActor))]
public sealed class ActorMoveTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
    {
        foreach (TimelineClip clip in GetClips())
            if (clip.asset is ActorMoveClip && clip.displayName == nameof(ActorMoveClip))
                clip.displayName = "Andar";
        return ScriptPlayable<ActorMoveMixer>.Create(graph, inputCount);
    }

    /// <summary>Na prévia do Editor, a posição volta ao normal quando a prévia acaba.</summary>
    public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
    {
        var actor = director.GetGenericBinding(this) as CutsceneActor;
        if (actor != null)
        {
            driver.AddFromName<Transform>(actor.gameObject, "m_LocalPosition");
            driver.AddFromName<Transform>(actor.gameObject, "m_LocalRotation");
        }
        base.GatherProperties(director, driver);
    }
}

public sealed class ActorMoveMixer : PlayableBehaviour
{
    const float TurnSeconds = 0.35f;

    public override void ProcessFrame(Playable playable, FrameData info, object playerData)
    {
        var actor = playerData as CutsceneActor;
        if (actor == null)
            return;
        Transform t = actor.transform;

        int count = playable.GetInputCount();
        // Se dois clips se sobrepõem, vale o que começou por último (os clips ficam em ordem de início).
        for (int i = count - 1; i >= 0; i--)
        {
            if (playable.GetInputWeight(i) <= 0f)
                continue;
            var input = (ScriptPlayable<ActorMoveBehaviour>)playable.GetInput(i);
            ActorMoveBehaviour b = input.GetBehaviour();
            if (b.destino == null)
                continue;

            if (!b.hasStart)
            {
                b.startPosition = b.origem != null ? b.origem.position : t.position;
                b.startRotation = b.origem != null ? b.origem.rotation : t.rotation;
                b.hasStart = true;
            }
            Vector3 from = b.origem != null ? b.origem.position : b.startPosition;
            Quaternion fromRotation = b.origem != null ? b.origem.rotation : b.startRotation;
            Vector3 to = b.destino.position;

            double time = input.GetTime(), duration = Math.Max(0.01, input.GetDuration());
            float n = Mathf.Clamp01((float)(time / duration));
            Vector3 position = Vector3.Lerp(from, to, b.Progress(n));

            Vector3 path = to - from;
            path.y = 0f;
            Quaternion facing = path.sqrMagnitude > 0.0025f ? Quaternion.LookRotation(path) : fromRotation;
            Quaternion rotation = Quaternion.Slerp(fromRotation, facing, Mathf.Clamp01((float)time / TurnSeconds));
            if (b.olharNoFim != null && n > 0.75f)
            {
                Vector3 look = b.olharNoFim.position - to;
                look.y = 0f;
                if (look.sqrMagnitude > 0.0025f)
                    rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(look), Mathf.SmoothStep(0f, 1f, (n - 0.75f) / 0.25f));
            }
            actor.Place(position, rotation);

            // Andando no meio do clip; para nas pontas (frear) para não "patinar".
            float moving = Mathf.Clamp01(Mathf.Min(n, 1f - n) / Mathf.Max(0.05f, b.suavizar));
            actor.SetWalkSpeed(b.velocidadeAnimacao * moving);
            return;
        }
        actor.SetWalkSpeed(0f);
    }

    public override void OnPlayableDestroy(Playable playable)
    {
        int count = playable.GetInputCount();
        for (int i = 0; i < count; i++)
        {
            var input = (ScriptPlayable<ActorMoveBehaviour>)playable.GetInput(i);
            if (input.IsValid())
                input.GetBehaviour().hasStart = false;
        }
    }
}
