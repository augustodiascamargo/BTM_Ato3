using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public sealed class MirrorMenuLayout : MonoBehaviour
{
    private void OnEnable() => Refresh();

    private void LateUpdate() => Refresh();

    public void Refresh()
    {
        RectTransform rect = (RectTransform)transform;
        RectTransform viewport = rect.parent as RectTransform;
        if (viewport == null || viewport.rect.width <= 0 || viewport.rect.height <= 0)
            return;
        float cover = Mathf.Max(viewport.rect.width / 2020f, viewport.rect.height / 1238f);
        // Only the surrounding wall may be cropped, never the frame or its controls.
        float scale = Mathf.Min(cover, viewport.rect.height / 1060f, viewport.rect.width / 720f);
        rect.localScale = Vector3.one * scale;
        rect.anchoredPosition = Vector2.zero;
    }
}
