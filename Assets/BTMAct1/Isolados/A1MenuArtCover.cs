using UnityEngine;

public sealed class A1MenuArtCover : MonoBehaviour
{
    const float Width = 2020f, Height = 1238f;

    void OnEnable() => Refresh();

    void LateUpdate() => Refresh();

    public void Refresh()
    {
        RectTransform rect = (RectTransform)transform;
        RectTransform parent = rect.parent as RectTransform;
        if (parent == null || parent.rect.width <= 0f || parent.rect.height <= 0f) return;
        float scale = Mathf.Max(parent.rect.width / Width, parent.rect.height / Height);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(Width, Height);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * scale;
    }
}
