using System;
using UnityEngine;
using UnityEngine.Timeline;

public enum Act3ActionMode
{
    [Tooltip("Repete a animação durante o clip (falar, procurar...).")] Loop,
    [Tooltip("Toca uma vez, na velocidade normal.")] Once,
    [Tooltip("Toca de trás para frente, esticada no tempo do clip (ex.: Death01 ao contrário = levantar).")] Reverse,
    [Tooltip("Fica parado no último quadro (ex.: caído no chão).")] HoldLastFrame,
}

/// <summary>
/// Clip de ator: o personagem vai de "De" até "Até" andando (ou fica em "De" se "Até" estiver vazio),
/// vira para "Virar para" quando para, olha com a cabeça para "Olhar para" e pode tocar uma animação.
/// "De" vazio = continua de onde o clip anterior terminou.
/// </summary>
[Serializable]
public sealed class Act3ActorClip : Act3ClipBase
{
    public ExposedReference<Transform> from;
    public ExposedReference<Transform> to;
    [Tooltip("Para onde o corpo vira quando está parado. Vazio = rotação do marcador.")]
    public ExposedReference<Transform> faceTarget;
    [Tooltip("Para onde a cabeça olha. Se for um personagem, mira a cabeça dele.")]
    public ExposedReference<Transform> lookAt;
    [Range(0f, 1f)] public float lookWeight = 0.8f;
    [Tooltip("Parte do clip usada para andar (o resto é parado).")]
    [Range(0.1f, 1f)] public float walkPortion = 1f;

    [Header("Animação (opcional)")]
    public AnimationClip action;
    public Act3ActionMode actionMode = Act3ActionMode.Loop;
    [Tooltip("Mantém a pose final da animação depois do clip (ex.: continuar caído).")]
    public bool holdPoseAfterClip;
}

[TrackColor(0.55f, 0.85f, 0.45f)]
[TrackClipType(typeof(Act3ActorClip))]
[TrackBindingType(typeof(Act3Actor))]
public sealed class Act3ActorTrack : Act3TrackBase
{
    const float TurnSeconds = 0.6f;
    const float ActionBlend = 0.3f;

    public override void Evaluate(Act3ClipMixer mixer, object binding, double time)
    {
        Act3Actor actor = binding as Act3Actor;
        int index = mixer.Current(time);
        if (actor == null || index < 0)
            return;
        TimelineClip clip = mixer.clips[index];
        Act3ActorClip data = clip.asset as Act3ActorClip;
        if (data == null)
            return;

        bool inside = time >= clip.start && time <= clip.end;
        double elapsed = Math.Max(0.0, time - clip.start);            // continua contando depois do fim (giro termina)
        double local = Math.Min(elapsed, clip.duration);              // tempo dentro do clip (animação)
        Pose(mixer, index, elapsed, out Vector3 pos, out Quaternion rot, out float speed);
        if (!inside)
            speed = 0f;

        // Animação extra.
        AnimationClip anim = null;
        float animTime = 0f, animWeight = 0f;
        if (data.action != null && (inside || data.holdPoseAfterClip || time < clip.start))
        {
            anim = data.action;
            float length = Mathf.Max(0.01f, anim.length);
            float u = Act3ClipMixer.Progress(clip, time);
            switch (data.actionMode)
            {
                case Act3ActionMode.Loop: animTime = (float)local % length; break;
                case Act3ActionMode.Once: animTime = Mathf.Min((float)local, length); break;
                case Act3ActionMode.Reverse: animTime = length * (1f - u); break;
                default: animTime = length; break;
            }
            if (!inside)
                animWeight = 1f;
            else
            {
                float fadeIn = data.actionMode == Act3ActionMode.HoldLastFrame || index == 0 || PreviousHolds(mixer, index)
                    ? 1f : Mathf.Clamp01((float)local / ActionBlend);
                float fadeOut = data.holdPoseAfterClip ? 1f : Mathf.Clamp01((float)(clip.end - time) / ActionBlend);
                animWeight = Mathf.Min(fadeIn, fadeOut);
            }
        }

        Transform look = mixer.Resolve(data.lookAt);
        actor.ApplyPose(pos, rot, speed, anim, animTime, animWeight, look, look != null ? data.lookWeight : 0f);
    }

    static bool PreviousHolds(Act3ClipMixer mixer, int index)
    {
        Act3ActorClip prev = mixer.clips[index - 1].asset as Act3ActorClip;
        return prev != null && prev.action != null && (prev.holdPoseAfterClip || prev.actionMode == Act3ActionMode.HoldLastFrame)
               && mixer.clips[index - 1].end >= mixer.clips[index].start - 0.05;
    }

    /// <summary>Posição e rotação do ator no tempo local do clip (recursivo para "De" vazio).</summary>
    static void Pose(Act3ClipMixer mixer, int index, double local, out Vector3 pos, out Quaternion rot, out float speed)
    {
        TimelineClip clip = mixer.clips[index];
        Act3ActorClip data = (Act3ActorClip)clip.asset;
        speed = 0f;

        Transform a = mixer.Resolve(data.from);
        Vector3 startPos;
        Quaternion startRot;
        if (a != null)
        {
            startPos = a.position;
            startRot = a.rotation;
        }
        else if (index > 0 && mixer.clips[index - 1].asset is Act3ActorClip)
            Pose(mixer, index - 1, clip.start - mixer.clips[index - 1].start, out startPos, out startRot, out _);
        else
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            startPos = Vector3.zero;
            startRot = Quaternion.identity;
            if (mixer.clips.Length == 0)
                return;
        }

        Transform b = mixer.Resolve(data.to);
        Transform face = mixer.Resolve(data.faceTarget);
        float walkTime = (float)clip.duration * data.walkPortion;
        float t = (float)local;

        if (b == null || (b.position - startPos).sqrMagnitude < 0.0004f)
        {
            pos = b != null ? b.position : startPos;
            Quaternion end = face != null ? FaceRotation(pos, face.position, startRot) : (b != null ? b.rotation : startRot);
            rot = Quaternion.Slerp(startRot, end, Mathf.SmoothStep(0f, 1f, t / TurnSeconds));
            return;
        }

        Vector3 delta = b.position - startPos;
        Quaternion walkRot = FaceRotation(startPos, b.position, startRot);
        if (t < walkTime)
        {
            // Acelera e freia um pouco nas pontas.
            float u = t / walkTime;
            float eased = EaseWalk(u);
            pos = startPos + delta * eased;
            float distance = delta.magnitude;
            speed = distance / walkTime * EaseWalkSlope(u);
            rot = Quaternion.Slerp(startRot, walkRot, Mathf.SmoothStep(0f, 1f, t / 0.35f));
        }
        else
        {
            pos = b.position;
            Quaternion end = face != null ? FaceRotation(pos, face.position, walkRot) : b.rotation;
            rot = Quaternion.Slerp(walkRot, end, Mathf.SmoothStep(0f, 1f, (t - walkTime) / TurnSeconds));
        }
    }

    // Curva com 15% de aceleração e 15% de frenagem.
    const float Ramp = 0.15f;
    static float EaseWalk(float u)
    {
        float v = 1f / (1f - Ramp); // velocidade máxima normalizada
        if (u < Ramp) return 0.5f * v * u * u / Ramp;
        if (u > 1f - Ramp) { float r = 1f - u; return 1f - 0.5f * v * r * r / Ramp; }
        return 0.5f * v * Ramp + v * (u - Ramp);
    }

    static float EaseWalkSlope(float u)
    {
        float v = 1f / (1f - Ramp);
        if (u < Ramp) return v * u / Ramp;
        if (u > 1f - Ramp) return v * (1f - u) / Ramp;
        return v;
    }

    static Quaternion FaceRotation(Vector3 from, Vector3 target, Quaternion fallback)
    {
        Vector3 dir = target - from;
        dir.y = 0f;
        return dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : fallback;
    }
}
