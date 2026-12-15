using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BTMObjectiveBox
{
    public static readonly Vector2 Position = new Vector2(-226f, -24f);
    public static readonly Vector2 Size = new Vector2(600f, 150f);
    public static readonly Vector2 Padding = new Vector2(44f, 30f);
    public static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f);
    public static readonly Color Bronze = new Color(0.91f, 0.79f, 0.55f);
    public const float MinSize = 15f;
    public const float MaxSize = 22f;

    static Sprite wood;

    public static Image Panel(GameObject go, float height = 0f)
    {
        Image image = go.GetComponent<Image>();
        if (image == null) image = go.AddComponent<Image>();
        if (wood == null) wood = Resources.Load<Sprite>("HUD/Caixa_Grande");
        if (wood != null)
        {
            image.sprite = wood;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 4.5f;
            image.color = Color.white;
        }
        else image.color = new Color(0.04f, 0.05f, 0.06f, 0.92f);
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = Position;
        rect.sizeDelta = new Vector2(Size.x, height > 0f ? height : Size.y);
        return image;
    }

    public static void Body(TMP_Text text, float top = -1f, float bottom = -1f)
    {
        if (text == null) return;
        TMP_FontAsset font = BTMTypography.Body;
        if (font != null && text.font != font)
        {
            text.font = font;
            if (font.material != null) text.fontSharedMaterial = font.material;
        }
        text.fontStyle = FontStyles.Normal;
        text.color = Paper;
        text.characterSpacing = 0f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.enableAutoSizing = true;
        text.fontSizeMin = MinSize;
        text.fontSizeMax = MaxSize;
        text.fontSize = MaxSize;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(Padding.x, bottom >= 0f ? bottom : Padding.y);
        rect.offsetMax = new Vector2(-Padding.x, -(top >= 0f ? top : Padding.y));
    }

    public static void Header(TMP_Text text, float top = 24f)
    {
        if (text == null) return;
        TMP_FontAsset font = BTMTypography.Title;
        if (font != null && text.font != font)
        {
            text.font = font;
            if (font.material != null) text.fontSharedMaterial = font.material;
        }
        text.fontStyle = FontStyles.Normal;
        text.color = Bronze;
        text.characterSpacing = 1.5f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = 16f;
        text.fontSize = 16f;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -top);
        rect.sizeDelta = new Vector2(-Padding.x * 2f, 22f);
    }
}
