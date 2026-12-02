using System;
using UnityEngine;
using UnityEngine.Timeline;

/// <summary>
/// Plano de câmera: a câmera vai do marcador "De" ao marcador "Até" (opcional) durante o clip.
/// Com "Olhar para", ela mira o alvo (ex.: a cabeça do personagem) em vez de usar a rotação do marcador.
/// Para mudar um plano: mova os marcadores em Act3_Cutscene3D/Cameras na cena, ou troque-os aqui.
/// Clips encostados = corte seco; clips sobrepostos = transição suave entre os planos.
/// </summary>
[Serializable]
public sealed class Act3ShotClip : Act3ClipBase
{
    public ExposedReference<Transform> from;
    [Tooltip("Opcional: a câmera desliza de 'De' até aqui.")]
    public ExposedReference<Transform> to;
    [Tooltip("Opcional: alvo que a câmera segue com o olhar.")]
    public ExposedReference<Transform> lookAt;
    public Vector3 lookOffset = Vector3.zero;
    [Range(10f, 90f)] public float fieldOfView = 40f;
    [Tooltip("Tremida de câmera na mão (graus).")]
    [Range(0f, 2f)] public float handheld = 0.25f;

    public bool Evaluate(Act3ClipMixer mixer, float u, double time, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        Transform a = mixer.Resolve(from);
        if (a == null)
            return false;
        Transform b = mixer.Resolve(to);
        Transform target = mixer.Resolve(lookAt);
        float e = Mathf.SmoothStep(0f, 1f, u);
        position = b != null ? Vector3.Lerp(a.position, b.position, e) : a.position;
        if (target != null)
        {
            Vector3 dir = target.position + lookOffset - position;
            rotation = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : a.rotation;
        }
        else
            rotation = b != null ? Quaternion.Slerp(a.rotation, b.rotation, e) : a.rotation;

        if (handheld > 0f)
        {
            float t = (float)time * 0.35f;
            rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 1.7f) - 0.5f) * handheld * 2f,
                                         (Mathf.PerlinNoise(4.1f, t) - 0.5f) * handheld * 2f, 0f);
        }
        return true;
    }
}

[TrackColor(0.35f, 0.6f, 0.9f)]
[TrackClipType(typeof(Act3ShotClip))]
[TrackBindingType(typeof(Camera))]
public sealed class Act3ShotTrack : Act3TrackBase
{
    public override void Evaluate(Act3ClipMixer mixer, object binding, double time)
    {
        Camera cam = binding as Camera;
        int index = mixer.Current(time);
        if (cam == null || index < 0)
            return;
        TimelineClip clip = mixer.clips[index];
        Act3ShotClip shot = clip.asset as Act3ShotClip;
        if (shot == null || !shot.Evaluate(mixer, Act3ClipMixer.Progress(clip, time), time, out Vector3 pos, out Quaternion rot))
            return;
        float fov = shot.fieldOfView;

        // Sobreposição com o plano anterior: mistura suave.
        if (index > 0)
        {
            TimelineClip previous = mixer.clips[index - 1];
            Act3ShotClip prevShot = previous.asset as Act3ShotClip;
            if (prevShot != null && time < previous.end && previous.end > clip.start &&
                prevShot.Evaluate(mixer, Act3ClipMixer.Progress(previous, time), time, out Vector3 pPos, out Quaternion pRot))
            {
                float w = Mathf.SmoothStep(0f, 1f, (float)((time - clip.start) / (previous.end - clip.start)));
                pos = Vector3.Lerp(pPos, pos, w);
                rot = Quaternion.Slerp(pRot, rot, w);
                fov = Mathf.Lerp(prevShot.fieldOfView, fov, w);
            }
        }
        cam.transform.SetPositionAndRotation(pos, rot);
        cam.fieldOfView = fov;
    }
}
