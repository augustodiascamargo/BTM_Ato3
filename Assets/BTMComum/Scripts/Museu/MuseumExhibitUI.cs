using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Placa de descrição de uma peça do museu, no estilo da HUD do jogo: caixa de madeira (HUD/Caixa_Grande),
/// a era em bronze, o nome na fonte de título (IM Fell) e o texto na fonte de leitura (Source Serif).
/// O jogo pausa enquanto a placa está aberta; E ou Esc fecham.
/// </summary>
public sealed class MuseumExhibitUI : MonoBehaviour
{
    static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Bronze = new Color(0.78f, 0.6f, 0.38f);
    static readonly Color Ink = new Color(0.07f, 0.075f, 0.09f, 0.82f);

    static MuseumExhibitUI instance;
    static float closedAt = -10f;

    CanvasGroup group;
    RectTransform box;
    TMP_Text era, title, body;
    bool open;
    float openedAt;
    float previousTimeScale = 1f;

    /// <summary>Aberta, ou fechada há instantes (o mesmo E que fecha não pode abrir de novo nem acionar outra coisa).</summary>
    public static bool IsOpen => (instance != null && instance.open) || Time.unscaledTime < closedAt + 0.25f;

    public static void Show(MuseumExhibitCatalog.Entry entry)
    {
        if (entry == null || IsOpen) return;
        if (instance == null) instance = new GameObject("Placa_Do_Museu").AddComponent<MuseumExhibitUI>();
        instance.Open(entry);
    }

    void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Image dim = Panel("Fundo", transform, null, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform);

        Sprite wood = Resources.Load<Sprite>("HUD/Caixa_Grande");
        Image frame = Panel("Placa", transform, wood, wood != null ? Color.white : Ink);
        if (wood != null)
        {
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 3f;
        }
        box = frame.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.sizeDelta = new Vector2(1060f, 640f);

        era = Label("Era", box, Act3Fonts.Body, 19f, Bronze, TextAlignmentOptions.Center);
        era.characterSpacing = 6f;
        era.fontStyle = FontStyles.UpperCase;
        Place(era.rectTransform, -64f, 30f);

        title = Label("Nome", box, ProjectFonts.Title, 50f, Paper, TextAlignmentOptions.Center);
        Place(title.rectTransform, -98f, 62f);

        Image rule = Panel("Fio", box, null, new Color(Bronze.r, Bronze.g, Bronze.b, 0.8f));
        rule.rectTransform.anchorMin = rule.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        rule.rectTransform.sizeDelta = new Vector2(420f, 2f);
        rule.rectTransform.anchoredPosition = new Vector2(0f, -172f);

        body = Label("Texto", box, Act3Fonts.Body, 24f, Paper, TextAlignmentOptions.TopJustified);
        body.lineSpacing = 8f;
        body.paragraphSpacing = 14f;
        body.enableAutoSizing = true;
        body.fontSizeMin = 16f;
        body.fontSizeMax = 24f;
        RectTransform b = body.rectTransform;
        b.anchorMin = Vector2.zero;
        b.anchorMax = Vector2.one;
        b.offsetMin = new Vector2(96f, 104f);
        b.offsetMax = new Vector2(-96f, -196f);

        // Rodapé como o selo de interação: tecla redonda + palavra.
        TMP_Text hint = Label("Fechar", box, Act3Fonts.Body, 18f, new Color(Paper.r, Paper.g, Paper.b, 0.75f), TextAlignmentOptions.Center);
        hint.text = "<font-weight=700>E</font-weight>   ·   fechar";
        RectTransform h = hint.rectTransform;
        h.anchorMin = h.anchorMax = new Vector2(0.5f, 0f);
        h.sizeDelta = new Vector2(400f, 30f);
        h.anchoredPosition = new Vector2(0f, 58f);
    }

    void Open(MuseumExhibitCatalog.Entry entry)
    {
        era.text = entry.Era;
        title.text = entry.Title;
        body.text = entry.Text;
        open = true;
        openedAt = Time.unscaledTime;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        group.blocksRaycasts = true;
    }

    void Close()
    {
        open = false;
        closedAt = Time.unscaledTime;
        Time.timeScale = previousTimeScale;
        group.blocksRaycasts = false;
    }

    void Update()
    {
        float t = open ? Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.22f) : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, open ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        box.localScale = Vector3.one * (open ? Mathf.Lerp(0.96f, 1f, 1f - (1f - t) * (1f - t)) : 1f);
        if (open && Time.unscaledTime > openedAt + 0.2f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)))
            Close();
    }

    void OnDestroy()
    {
        if (open) Time.timeScale = previousTimeScale;
        if (instance == this) instance = null;
    }

    // ------------------------------------------------------------------ peças de interface
    static Image Panel(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, float top, float height)
    {
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.offsetMin = new Vector2(80f, top - height);
        r.offsetMax = new Vector2(-80f, top);
    }
}
