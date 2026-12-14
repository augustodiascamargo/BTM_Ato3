using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine.Timeline;

[CustomTimelineEditor(typeof(SubtitleClip))]
public sealed class SubtitleClipEditor : ClipEditor
{
    public override void OnCreate(TimelineClip clip, TrackAsset track, TimelineClip clonedFrom)
    {
        if (clip.asset is SubtitleClip s)
        {
            clip.duration = SubtitleClip.RecommendedSeconds(s.text);
            clip.displayName = s.DisplayName;
        }
    }

    public override void OnClipChanged(TimelineClip clip)
    {
        if (clip.asset is SubtitleClip s && clip.displayName != s.DisplayName && !string.IsNullOrEmpty(s.text))
            clip.displayName = s.DisplayName;
    }
}

public static class SubtitleTools
{
    [MenuItem("Beyond The Mirror/Ato 3/Cutscene: ajustar duração das legendas", priority = 30)]
    public static void FitDurations()
    {
        TimelineAsset timeline = TimelineEditor.inspectedAsset;
        if (timeline == null)
        {
            EditorUtility.DisplayDialog("Legendas", "Abra a cutscene na janela Timeline primeiro.", "OK");
            return;
        }
        Undo.RecordObject(timeline, "Ajustar legendas");
        int n = 0;
        foreach (TrackAsset track in timeline.GetOutputTracks())
            if (track is SubtitleTrack)
                foreach (TimelineClip clip in track.GetClips())
                    if (clip.asset is SubtitleClip s)
                    {
                        clip.duration = SubtitleClip.RecommendedSeconds(s.text);
                        n++;
                    }
        EditorUtility.SetDirty(timeline);
        TimelineEditor.Refresh(RefreshReason.ContentsModified);
        UnityEngine.Debug.Log("Legendas ajustadas: " + n + ".");
    }
}
