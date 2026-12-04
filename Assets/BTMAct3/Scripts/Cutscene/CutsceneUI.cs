using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela da cutscene: barras de cinema (letterbox), fade para preto, legenda (personagem + fala) e o aviso
/// "segure para pular". Mesmo visual das cartelas do Ato 3 (Act3Cards).
/// Roda também no Editor (ExecuteAlways) para as legendas e fades aparecerem ao arrastar a agulha da Timeline.
/// Os objetos da tela são criados na hora e não são salvos na cena.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class CutsceneUI : MonoBehaviour
{
    [Header("Legenda")]
    [SerializeField] Color speakerColor = new Color(0.91f, 0.79f, 0.55f);
    [SerializeField] Color lineColor = new Color(0.93f, 0.92f, 0.87f);
    [SerializeField] float speakerSize = 28f;
    [SerializeField] float lineSize = 34f;

    [Header("Barras de cinema")]
    [Tooltip("Altura de cada barra (fração da tela) com o letterbox todo aberto.")]
    [SerializeField, Range(0f, 0.2f)] float barHeight = 0.11f;

    /// <summary>0 = sem barras, 1 = barras inteiras.</summary>
    public float Letterbox { get => letterbox; set { letterbox = Mathf.Clamp01(value); Refresh(); } }
    /// <summary>0 = imagem normal, 1 = tela preta.</summary>
    public float Fade { get => fade; set { fade = Mathf.Clamp01(value); Refresh(); } }
    /// <summary>Fade pedido por uma trilha de Fade da Timeline (somado ao Fade do diretor).</summary>
    public float TimelineFade { get => timelineFade; set { timelineFade = Mathf.Clamp01(value); Refresh(); } }

    float letterbox, fade, timelineFade;
    string speaker = "", line = "";
    float subtitleAlpha;
    float skipProgress;
    bool skipVisible;

    GameObject root;
    RectTransform topBar, bottomBar;
    Image fadeImage;
    CanvasGroup subtitleGroup;
    TMP_Text speakerText, lineText;
    CanvasGroup skipGroup;
    TMP_Text skipText;
    RectTransform skipFill;

    void OnEnable() => Build();

    void OnDisable()
    {
        if (root != null)
        {
            if (Application.isPlaying) Destroy(root); else DestroyImmediate(root);
        }
        root = null;
    }

    // ------------------------------------------------------------------ API usada pelas trilhas e pelo diretor
    public void SetSubtitle(string who, string text, float alpha)
    {
        speaker = who ?? "";
        line = text ?? "";
        subtitleAlpha = Mathf.Clamp01(alpha);
        Refresh();
    }

    public void ClearSubtitle() => SetSubtitle("", "", 0f);

    public void SetSkip(bool visible, float progress)
    {
        skipVisible = visible;
        skipProgress = Mathf.Clamp01(progress);
        Refresh();
    }

    // ------------------------------------------------------------------ tela
    void Refresh()
    {
        if (root == null)
            Build();
        if (root == null)
            return;

        float h = barHeight * letterbox;
        topBar.anchorMin = new Vector2(0f, 1f - h);
        bottomBar.anchorMax = new Vector2(1f, h);

        fadeImage.color = new Color(0f, 0f, 0f, Mathf.Max(fade, timelineFade));

        bool diary = speaker.ToLowerInvariant().Contains("diário") || speaker.ToLowerInvariant().Contains("diario");
        speakerText.text = speaker.ToUpperInvariant();
        lineText.text = line;
        // O nome fica logo acima da fala, mesmo quando a fala quebra em duas linhas.
        float lineHeight = string.IsNullOrEmpty(line) ? 0f : lineText.GetPreferredValues(line, lineText.rectTransform.sizeDelta.x, 0f).y;
        speakerText.rectTransform.anchoredPosition = new Vector2(0f, lineText.rectTransform.anchoredPosition.y + lineHeight + 4f);
        lineText.fontStyle = string.IsNullOrEmpty(speaker) || diary ? FontStyles.Italic : FontStyles.Normal;
        subtitleGroup.alpha = string.IsNullOrEmpty(line) ? 0f : subtitleAlpha;
        // Legenda logo acima da barra de baixo (sobe junto com o letterbox).
        ((RectTransform)subtitleGroup.transform).anchorMin = new Vector2(0.5f, Mathf.Max(h, 0.04f) + 0.015f);
        ((RectTransform)subtitleGroup.transform).anchorMax = ((RectTransform)subtitleGroup.transform).anchorMin;

        skipGroup.alpha = skipVisible ? 1f : 0f;
        skipFill.anchorMax = new Vector2(skipProgress, 1f);
    }

    void Build()
    {
        if (root != null)
            return;
        root = new GameObject("Tela_Cutscene", typeof(RectTransform));
        root.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2900; // abaixo das cartelas (3000)
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        fadeImage = Panel("Fade", Vector2.zero, Vector2.one, Color.clear).GetComponent<Image>();
        topBar = Panel("Barra_Cima", new Vector2(0f, 1f), Vector2.one, Color.black);
        bottomBar = Panel("Barra_Baixo", Vector2.zero, new Vector2(1f, 0f), Color.black);
        // O fade cobre a cena mas fica atrás das barras e da legenda.
        fadeImage.transform.SetAsFirstSibling();

        GameObject sub = new GameObject("Legenda", typeof(RectTransform));
        sub.transform.SetParent(root.transform, false);
        RectTransform subRect = (RectTransform)sub.transform;
        subRect.pivot = new Vector2(0.5f, 0f);
        subRect.sizeDelta = new Vector2(1500f, 170f);
        subtitleGroup = sub.AddComponent<CanvasGroup>();
        speakerText = Text("Personagem", sub.transform, speakerSize, speakerColor, new Vector2(0f, 120f), new Vector2(1500f, 44f));
        speakerText.fontStyle = FontStyles.Bold;
        speakerText.characterSpacing = 4f;
        lineText = Text("Fala", sub.transform, lineSize, lineColor, new Vector2(0f, 50f), new Vector2(1500f, 110f));
        lineText.alignment = TextAlignmentOptions.Bottom; // cresce para cima a partir da base
        lineText.outlineWidth = 0.18f;
        lineText.outlineColor = new Color32(0, 0, 0, 200);
        speakerText.outlineWidth = 0.18f;
        speakerText.outlineColor = new Color32(0, 0, 0, 200);

        GameObject skip = new GameObject("Pular", typeof(RectTransform));
        skip.transform.SetParent(root.transform, false);
        RectTransform skipRect = (RectTransform)skip.transform;
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1f, 0f);
        skipRect.pivot = new Vector2(1f, 0f);
        skipRect.anchoredPosition = new Vector2(-40f, 26f);
        skipRect.sizeDelta = new Vector2(420f, 40f);
        skipGroup = skip.AddComponent<CanvasGroup>();
        skipText = Text("Texto", skip.transform, 19f, new Color(1f, 1f, 1f, 0.75f), new Vector2(0f, 8f), new Vector2(420f, 32f));
        skipText.alignment = TextAlignmentOptions.Right;
        skipText.text = "Segure Espaço ou Esc para pular";
        // Barrinha embaixo do texto: enche enquanto a tecla está segurada.
        RectTransform track = Bar("Trilho", skip.transform, new Color(1f, 1f, 1f, 0.15f));
        skipFill = Bar("Progresso", track, speakerColor);
        skipFill.anchorMin = Vector2.zero;
        skipFill.offsetMin = skipFill.offsetMax = Vector2.zero;

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        Refresh();
    }

    static RectTransform Bar(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, 4f);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    RectTransform Panel(string name, Vector2 min, Vector2 max, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(root.transform, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static TMP_Text Text(string name, Transform parent, float size, Color color, Vector2 position, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;
        return text;
    }
}
