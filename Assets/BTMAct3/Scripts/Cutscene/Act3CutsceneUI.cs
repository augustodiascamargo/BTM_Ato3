using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela da cutscene 3D: barras de cinema, legenda (personagem + fala, no visual das cartelas),
/// tela preta para fades e o aviso de "segure para pular". Montada sozinha no Play.
/// As trilhas da Timeline (legenda e fade) escrevem aqui.
/// </summary>
public sealed class Act3CutsceneUI : MonoBehaviour
{
    [Tooltip("Altura de cada barra de cinema, em fração da tela.")]
    [SerializeField, Range(0f, 0.2f)] float barHeight = 0.1f;

    static readonly Color Gold = new Color(0.91f, 0.79f, 0.55f);
    static readonly Color Paper = new Color(0.93f, 0.92f, 0.87f);

    bool built;
    RectTransform topBar, bottomBar;
    Image fadeImage, skipFill;
    CanvasGroup subtitleGroup, skipGroup;
    TMP_Text speakerText, lineText;
    float barsShown, barsTarget;

    public void ShowBars(bool on)
    {
        EnsureBuilt();
        barsTarget = on ? 1f : 0f;
    }

    /// <summary>Legenda embaixo. Fala sem personagem (narração) sai em itálico.</summary>
    public void SetSubtitle(string speaker, string text, float alpha)
    {
        if (!EnsureBuilt())
            return;
        speakerText.text = string.IsNullOrEmpty(speaker) ? "" : speaker.ToUpperInvariant();
        lineText.text = text ?? "";
        lineText.fontStyle = string.IsNullOrEmpty(speaker) ? FontStyles.Italic : FontStyles.Normal;
        subtitleGroup.alpha = alpha;
    }

    /// <summary>0 = imagem limpa, 1 = tela toda preta.</summary>
    public void SetFade(float black)
    {
        if (!EnsureBuilt())
            return;
        fadeImage.color = new Color(0f, 0f, 0f, Mathf.Clamp01(black));
    }

    public void SetSkip(float progress, bool visible)
    {
        if (!EnsureBuilt())
            return;
        skipGroup.alpha = visible ? 1f : 0f;
        skipFill.fillAmount = Mathf.Clamp01(progress);
    }

    public void Clear()
    {
        if (!built)
            return;
        SetSubtitle("", "", 0f);
        SetSkip(0f, false);
    }

    void Update()
    {
        if (!built)
            return;
        barsShown = Mathf.MoveTowards(barsShown, barsTarget, Time.unscaledDeltaTime * 1.5f);
        float h = barHeight * Mathf.SmoothStep(0f, 1f, barsShown);
        topBar.anchorMin = new Vector2(0f, 1f - h);
        bottomBar.anchorMax = new Vector2(1f, h);
    }

    bool EnsureBuilt()
    {
        if (built)
            return true;
        if (!Application.isPlaying)
            return false; // no Editor (prévia da Timeline) não cria interface
        built = true;

        GameObject root = new GameObject("Act3_CutsceneUI_Canvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2900; // abaixo das cartelas (3000)
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        topBar = Box(root.transform, "Barra_Cima", Color.black).rectTransform;
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = Vector2.one;
        bottomBar = Box(root.transform, "Barra_Baixo", Color.black).rectTransform;
        bottomBar.anchorMin = Vector2.zero;
        bottomBar.anchorMax = new Vector2(1f, 0f);

        GameObject sub = new GameObject("Legenda", typeof(RectTransform), typeof(CanvasGroup));
        sub.transform.SetParent(root.transform, false);
        RectTransform subRect = (RectTransform)sub.transform;
        subRect.anchorMin = subRect.anchorMax = new Vector2(0.5f, 0f);
        subRect.pivot = new Vector2(0.5f, 0f);
        subRect.anchoredPosition = new Vector2(0f, 40f);
        subRect.sizeDelta = new Vector2(1500f, 190f);
        subtitleGroup = sub.GetComponent<CanvasGroup>();
        subtitleGroup.alpha = 0f;
        speakerText = Text(sub.transform, "Personagem", 24f, Gold, new Vector2(0f, 140f), new Vector2(1500f, 40f));
        speakerText.fontStyle = FontStyles.Bold;
        speakerText.characterSpacing = 4f;
        lineText = Text(sub.transform, "Fala", 32f, Paper, new Vector2(0f, 0f), new Vector2(1500f, 140f));
        lineText.verticalAlignment = VerticalAlignmentOptions.Top;
        lineText.rectTransform.pivot = new Vector2(0.5f, 0f);
        lineText.outlineWidth = 0.18f;
        lineText.outlineColor = new Color32(0, 0, 0, 200);

        GameObject skip = new GameObject("Pular", typeof(RectTransform), typeof(CanvasGroup));
        skip.transform.SetParent(root.transform, false);
        RectTransform skipRect = (RectTransform)skip.transform;
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 1f);
        skipRect.pivot = new Vector2(1f, 1f);
        skipRect.anchoredPosition = new Vector2(-40f, -30f);
        skipRect.sizeDelta = new Vector2(460f, 50f);
        skipGroup = skip.GetComponent<CanvasGroup>();
        skipGroup.alpha = 0f;
        TMP_Text hint = Text(skip.transform, "Dica", 18f, new Color(1f, 1f, 1f, 0.75f), new Vector2(0f, 8f), new Vector2(460f, 30f));
        hint.alignment = TextAlignmentOptions.Right;
        hint.text = "Segure Espaço ou Esc para pular";
        Image track = Box(skip.transform, "Barra", new Color(1f, 1f, 1f, 0.15f));
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0.35f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(1f, 0f);
        trackRect.sizeDelta = new Vector2(0f, 4f);
        skipFill = Box(track.transform, "Progresso", Gold);
        skipFill.type = Image.Type.Filled;
        skipFill.fillMethod = Image.FillMethod.Horizontal;
        skipFill.fillAmount = 0f;
        skipFill.sprite = WhiteSprite(); // Filled precisa de sprite
        Stretch(skipFill.rectTransform);

        fadeImage = Box(root.transform, "Fade", new Color(0f, 0f, 0f, 0f));
        Stretch(fadeImage.rectTransform);
        fadeImage.transform.SetSiblingIndex(0); // fade embaixo das barras e da legenda
        return true;
    }

    static Sprite white;
    static Sprite WhiteSprite()
    {
        if (white == null)
            white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        return white;
    }

    static Image Box(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static TMP_Text Text(Transform parent, string name, float size, Color color, Vector2 position, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;
        return text;
    }
}
