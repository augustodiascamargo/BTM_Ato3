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

    /// <summary>
    /// Falas dentro do balão oficial (OfficialInterface/DialogoComNome e DialogoNarracao), no mesmo lugar e
    /// com as mesmas medidas do MuseumDialogueUI. Use SetFramed a cada fala para trocar a moldura (com/sem nome).
    /// </summary>
    internal static (TMP_Text speaker, TMP_Text caption, Image frame) AddFramedLines(Transform parent, string speakerName, string captionName)
    {
        var host = new GameObject("Área da fala", typeof(RectTransform)).GetComponent<RectTransform>();
        host.SetParent(parent, false);
        Place(host, new Vector2(.11f, .064f), new Vector2(.89f, .333f));
        var frame = new GameObject("Balão", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter)).GetComponent<Image>();
        frame.transform.SetParent(host, false);
        frame.sprite = Resources.Load<Sprite>("OfficialInterface/DialogoComNome");
        frame.raycastTarget = false;
        var fitter = frame.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = frame.sprite != null ? frame.sprite.rect.width / frame.sprite.rect.height : 3452f / 1050f;

        var speaker = MakeText(speakerName, frame.transform, A1ProjectFonts.Body, 23f, GamePalette.Gold);
        speaker.fontStyle = FontStyles.Bold;
        speaker.characterSpacing = 1.2f;
        speaker.enableAutoSizing = true;
        speaker.fontSizeMin = 16f;
        speaker.fontSizeMax = 23f;
        Place(speaker.rectTransform, new Vector2(.157f, .788f), new Vector2(.414f, .912f));
        var caption = MakeText(captionName, frame.transform, A1ProjectFonts.Body, 34f, GamePalette.Ivory);
        caption.textWrappingMode = TextWrappingModes.Normal;
        caption.alignment = TextAlignmentOptions.MidlineLeft;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 21f;
        caption.fontSizeMax = 34f;
        caption.lineSpacing = 4f;
        Place(caption.rectTransform, new Vector2(.087f, .255f), new Vector2(.913f, .712f));
        return (speaker, caption, frame);
    }

    /// <summary>Fala com nome: moldura com aba. Narração: moldura sem aba, texto em itálico e um pouco mais alto.</summary>
    internal static void SetFramed(Image frame, TMP_Text speaker, TMP_Text caption, bool named)
    {
        Sprite sprite = Resources.Load<Sprite>(named ? "OfficialInterface/DialogoComNome" : "OfficialInterface/DialogoNarracao");
        if (sprite != null && frame.sprite != sprite)
            frame.sprite = sprite;
        speaker.gameObject.SetActive(named);
        caption.fontStyle = named ? FontStyles.Normal : FontStyles.Italic;
        Place(caption.rectTransform, named ? new Vector2(.087f, .255f) : new Vector2(.087f, .21f),
            named ? new Vector2(.913f, .712f) : new Vector2(.913f, .76f));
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
