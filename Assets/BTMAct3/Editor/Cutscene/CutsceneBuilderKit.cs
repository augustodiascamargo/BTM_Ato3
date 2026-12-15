using System;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

public static class CutsceneBuilderKit
{
    public static CutsceneDirector NewCutscene(string name, string timelinePath, bool playOnStart)
    {
        AssetDatabase.DeleteAsset(timelinePath);
        TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(timeline, timelinePath);

        GameObject root = new GameObject(name);
        PlayableDirector director = root.AddComponent<PlayableDirector>();
        director.playableAsset = timeline;
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.Hold;
        root.AddComponent<CutsceneUI>();
        CutsceneDirector cutscene = root.AddComponent<CutsceneDirector>();
        SerializedObject so = new SerializedObject(cutscene);
        so.FindProperty("playOnStart").boolValue = playOnStart;
        so.FindProperty("ui").objectReferenceValue = root.GetComponent<CutsceneUI>();
        so.ApplyModifiedPropertiesWithoutUndo();
        return cutscene;
    }

    public static TimelineAsset Timeline(CutsceneDirector c) => (TimelineAsset)c.Director.playableAsset;

    public static T Track<T>(CutsceneDirector c, string name, Object binding) where T : TrackAsset, new()
    {
        T track = Timeline(c).CreateTrack<T>(null, name);
        if (track is AnimationTrack anim)
            anim.trackOffset = TrackOffset.ApplySceneOffsets;
        if (binding != null)
            c.Director.SetGenericBinding(track, binding);
        return track;
    }

    public static void Bind<T>(CutsceneDirector c, ref ExposedReference<T> reference, T value) where T : Object
    {
        if (value == null) return;
        reference.exposedName = new PropertyName(GUID.Generate().ToString());
        c.Director.SetReferenceValue(reference.exposedName, value);
    }

    public static double Line(SubtitleTrack track, double start, string speaker, string text, double extra = 0)
    {
        TimelineClip clip = track.CreateClip<SubtitleClip>();
        var asset = (SubtitleClip)clip.asset;
        asset.speaker = speaker;
        asset.text = text;
        clip.start = start;
        clip.duration = SubtitleClip.RecommendedSeconds(text) + extra;
        clip.displayName = asset.DisplayName;
        return clip.end;
    }

    public static double Line(SubtitleTrack track, double start, string cardLine, double extra = 0)
    {
        int split = cardLine.IndexOf('|');
        return split > 0
            ? Line(track, start, cardLine.Substring(0, split).Trim(), cardLine.Substring(split + 1).Trim(), extra)
            : Line(track, start, "", cardLine.Trim(), extra);
    }

    public static TimelineClip Move(CutsceneDirector c, ActorMoveTrack track, double start, double duration,
        Transform from, Transform to, Transform lookAtEnd = null, float animSpeed = 1f)
    {
        TimelineClip clip = track.CreateClip<ActorMoveClip>();
        clip.start = start;
        clip.duration = duration;
        clip.displayName = "Andar até " + to.name;
        var asset = (ActorMoveClip)clip.asset;
        asset.velocidadeAnimacao = animSpeed;
        Bind(c, ref asset.origem, from);
        Bind(c, ref asset.destino, to);
        Bind(c, ref asset.olharNoFim, lookAtEnd);
        return clip;
    }

    public static TimelineClip Look(CutsceneDirector c, ActorLookTrack track, double start, double duration, Transform target, float weight = 1f)
    {
        TimelineClip clip = track.CreateClip<ActorLookClip>();
        clip.start = start;
        clip.duration = duration;
        clip.easeInDuration = Math.Min(0.4, duration * 0.3);
        clip.easeOutDuration = Math.Min(0.4, duration * 0.3);
        clip.displayName = "Olhar " + target.name;
        var asset = (ActorLookClip)clip.asset;
        asset.peso = weight;
        Bind(c, ref asset.alvo, target);
        return clip;
    }

    public static TimelineClip Fade(FadeTrack track, double start, double duration, FadeClip.Tipo type = FadeClip.Tipo.EscurecerEClarear)
    {
        TimelineClip clip = track.CreateClip<FadeClip>();
        clip.start = start;
        clip.duration = duration;
        ((FadeClip)clip.asset).tipo = type;
        clip.displayName = "Fade";
        return clip;
    }

    public static TimelineClip Shot(CutsceneDirector c, CinemachineTrack track, double start, double duration, CinemachineCamera cam)
    {
        TimelineClip clip = track.CreateClip<CinemachineShot>();
        clip.start = start;
        clip.duration = duration;
        clip.displayName = cam.name;
        var shot = (CinemachineShot)clip.asset;
        Bind(c, ref shot.VirtualCamera, (CinemachineVirtualCameraBase)cam);
        return clip;
    }

    public static TimelineClip Anim(AnimationTrack track, double start, AnimationClip anim, double duration = 0)
    {
        TimelineClip clip = track.CreateClip(anim);
        clip.start = start;
        if (duration > 0) clip.duration = duration;
        return clip;
    }

    public static Transform Point(Transform parent, string name, Vector3 position, float yaw = 0f)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, true);
        t.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return t;
    }

    public static CinemachineCamera Camera(Transform parent, string name, Vector3 position, Vector3 aim, float fov = 40f, Transform lookAt = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.rotation = Quaternion.LookRotation(aim - position);
        CinemachineCamera cam = go.AddComponent<CinemachineCamera>();
        LensSettings lens = cam.Lens;
        lens.FieldOfView = fov;
        lens.NearClipPlane = 0.05f;
        cam.Lens = lens;
        if (lookAt != null)
        {
            cam.LookAt = lookAt;
            CinemachineRotationComposer composer = go.AddComponent<CinemachineRotationComposer>();
            composer.Damping = new Vector2(0.6f, 0.6f);
        }
        return cam;
    }

    public static Vector3 OverShoulder(Vector3 listener, Vector3 speaker, float side = 0.45f, float back = 0.9f, float height = 1.65f)
    {
        Vector3 toSpeaker = speaker - listener;
        toSpeaker.y = 0f;
        toSpeaker = toSpeaker.sqrMagnitude > 0.0001f ? toSpeaker.normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, toSpeaker);
        return listener - toSpeaker * back + right * side + Vector3.up * height;
    }

    public static Vector3 Eyes(Vector3 feet, float height = 1.6f) => feet + Vector3.up * height;

    public static CinemachineBrain Brain(Camera camera)
    {
        CinemachineBrain brain = camera.GetComponent<CinemachineBrain>();
        if (brain == null) brain = camera.gameObject.AddComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        return brain;
    }

    public static CutsceneActor Actor(GameObject prefab, string name, Vector3 position, float yaw)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.name = name + "_Modelo";
        model.transform.SetParent(holder.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        return holder.AddComponent<CutsceneActor>();
    }

    public static Animator AnimatorOf(Component actor) => actor.GetComponentInChildren<Animator>();

    public static Transform HeadTarget(GameObject character)
    {
        Animator a = character.GetComponentInChildren<Animator>();
        Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
        return head != null ? head : character.transform;
    }
}
