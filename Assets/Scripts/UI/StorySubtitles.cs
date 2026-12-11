using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class StorySubtitles
{
    private static Texture2D shading;

    internal static void AddShade(Transform parent)
    {
        if (shading == null)
        {
            shading = new Texture2D(1, 64, TextureFormat.RGBA32, false)
            {
                name = "Degradê de legibilidade",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int i = 0; i < shading.height; i++)
            {
                float height = i / (float)(shading.height - 1);
                shading.SetPixel(0, i, new Color(.012f, .017f, .019f, Mathf.SmoothStep(.94f, 0f, height)));
            }
            shading.Apply(false, true);
        }

        var shade = new GameObject("Sombra inferior suave", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        shade.transform.SetParent(parent, false);
        Place(shade.rectTransform, Vector2.zero, new Vector2(1f, .36f));
        shade.texture = shading;
        shade.raycastTarget = false;
    }

    internal static (TMP_Text speaker, TMP_Text caption) AddLines(Transform parent, string speakerName, string captionName)
    {
        var stack = new GameObject("Legendas", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        stack.transform.SetParent(parent, false);
        var rect = stack.GetComponent<RectTransform>();
        Place(rect, new Vector2(.135f, .10f), new Vector2(.865f, .10f));
        rect.pivot = new Vector2(.5f, 0f);
        var layout = stack.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.LowerCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        stack.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var speaker = MakeText(speakerName, stack.transform, A1ProjectFonts.Body, 21f, GamePalette.Gold);
        speaker.fontStyle = FontStyles.Bold;
        speaker.characterSpacing = 1.2f;
        var caption = MakeText(captionName, stack.transform, A1ProjectFonts.Body, 35f, GamePalette.Ivory);
        caption.textWrappingMode = TextWrappingModes.Normal;
        caption.lineSpacing = 4f;
        return (speaker, caption);
    }

    internal static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(parent, false);
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    internal static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
