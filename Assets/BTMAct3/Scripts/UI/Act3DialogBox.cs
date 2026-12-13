using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Caixa de diálogo única do jogo, com a arte do time (Resources/HUD/Dialogo_Com_Nome e Dialogo; o Ato 1 usa
/// as mesmas imagens em OfficialInterface). Com personagem: o nome vai na aba de cima, na fonte de título;
/// sem personagem (narração): caixa sem aba e texto em itálico. O texto pode aparecer letra a letra (como no
/// Ato 1, com o mesmo som) e a dica "E / Espaço" fica no canto da caixa.
/// Usada pelas conversas do Ato 2 (PickupToastUI), pelas cartelas do Ato 3 (Act3Cards) e pelas legendas da cutscene.
/// O MuseumDialogueUI do Ato 1 copia as mesmas fontes, cores e dicas (Style*).
/// </summary>
public sealed class Act3DialogBox
{
    // Regiões medidas no PNG de 3452×1050 (fração da largura/altura, y contado de baixo para cima).
    static readonly Rect TabArea = new Rect(0.165f, 0.785f, 0.235f, 0.11f);
    static readonly Rect BodyArea = new Rect(0.075f, 0.18f, 0.86f, 0.54f);
    public const float Aspect = 3452f / 1050f;

    // Padrão visual das conversas nos três atos.
    public static readonly Color StyleSpeaker = new Color(0.93f, 0.81f, 0.56f);
    public static readonly Color StyleLine = new Color(0.94f, 0.92f, 0.86f);
    public static readonly Color StyleHint = new Color(0.91f, 0.79f, 0.55f, 0.85f);
    public const float CharactersPerSecond = 42f;
    public const string HintReveal = "E / Espaço · Mostrar tudo";
    public const string HintNext = "E / Espaço · Continuar";
    public const string HintClose = "E / Espaço · Fechar";

    public RectTransform Root { get; private set; }
    public CanvasGroup Group { get; private set; }
    public TMP_Text Speaker { get; private set; }
    public TMP_Text Line { get; private set; }
    public TMP_Text Hint { get; private set; }
    Image frame;
    bool typing;
    int total = -1;
    float shown;

    /// <summary>Ainda escrevendo a fala (letra a letra).</summary>
    public bool Revealing => typing && (total < 0 || shown < total);

    /// <summary>Cria a caixa presa à base da tela, com a largura pedida (a altura segue a proporção da arte).</summary>
    public static Act3DialogBox Create(Transform parent, float width, float bottom, float lineSize, Color speakerColor, Color lineColor)
    {
        Act3DialogBox box = new Act3DialogBox();
        GameObject root = new GameObject("Caixa_Dialogo", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);
        box.Root = (RectTransform)root.transform;
        box.Root.anchorMin = box.Root.anchorMax = new Vector2(0.5f, 0f);
        box.Root.pivot = new Vector2(0.5f, 0f);
        box.Root.anchoredPosition = new Vector2(0f, bottom);
        box.Root.sizeDelta = new Vector2(width, width / Aspect);
        box.Group = root.GetComponent<CanvasGroup>();
        box.Group.blocksRaycasts = false;

        GameObject frameGo = new GameObject("Moldura", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        frameGo.transform.SetParent(root.transform, false);
        box.frame = frameGo.GetComponent<Image>();
        box.frame.raycastTarget = false;
        box.frame.sprite = Resources.Load<Sprite>("HUD/Dialogo_Com_Nome");
        Fill(box.frame.rectTransform, new Rect(0f, 0f, 1f, 1f));

        box.Speaker = Text("Personagem", root.transform, lineSize * 0.85f, speakerColor, TabArea);
        box.Speaker.font = Act3Fonts.Title;
        box.Speaker.characterSpacing = 4f;
        box.Speaker.enableAutoSizing = true;
        box.Speaker.fontSizeMin = 12f;
        box.Speaker.fontSizeMax = lineSize * 0.85f;

        box.Line = Text("Fala", root.transform, lineSize, lineColor, BodyArea);
        box.Line.enableAutoSizing = true;
        box.Line.fontSizeMin = lineSize * 0.6f;
        box.Line.fontSizeMax = lineSize;

        // Dica de tecla no canto de baixo da moldura (igual nos três atos); vazia por padrão.
        box.Hint = Text("Dica", root.transform, 18f, StyleHint, new Rect(0.5f, 0.02f, 0.42f, 0.13f));
        box.Hint.alignment = TextAlignmentOptions.BottomRight;
        box.Hint.enableAutoSizing = true;
        box.Hint.fontSizeMin = 12f;
        box.Hint.fontSizeMax = 18f;
        box.Hint.text = "";
        return box;
    }

    /// <summary>Avança a escrita letra a letra (tempo real) com o mesmo som das conversas do Ato 1.</summary>
    public void Tick(float unscaledDelta)
    {
        if (!typing) return;
        if (total < 0)
        {
            if (!Line.gameObject.activeInHierarchy) return;
            Line.ForceMeshUpdate();
            total = Line.textInfo.characterCount;
            shown = 0f;
        }
        if (shown >= total) return;
        int before = Line.maxVisibleCharacters;
        shown = Mathf.Min(total, shown + unscaledDelta * CharactersPerSecond);
        Line.maxVisibleCharacters = Mathf.FloorToInt(shown);
        TMP_TextInfo info = Line.textInfo;
        int visible = Mathf.Min(Line.maxVisibleCharacters, info.characterCount);
        for (int i = Mathf.Max(0, before); i < visible; i++)
        {
            if (!char.IsLetterOrDigit(info.characterInfo[i].character)) continue;
            GameAudio.PlayDialogueBlip();
            break;
        }
        if (shown >= total) GameAudio.StopDialogueBlip();
    }

    /// <summary>Mostra o resto da fala de uma vez.</summary>
    public void RevealAll()
    {
        if (!typing) return;
        typing = false;
        Line.maxVisibleCharacters = 99999;
        GameAudio.StopDialogueBlip();
    }

    /// <summary>Dica padrão para quem avança com E/Espaço: "mostrar tudo" enquanto escreve, depois "continuar".</summary>
    public void RefreshHint(bool last = false)
    {
        if (Hint != null) Hint.text = Revealing ? HintReveal : last ? HintClose : HintNext;
    }

    /// <summary>Mostra a fala; sem personagem usa a caixa sem aba (narração).</summary>
    public void Show(string speaker, string line, bool italic, bool typewriter = false)
    {
        typing = typewriter;
        total = -1;
        shown = 0f;
        bool hasName = !string.IsNullOrEmpty(speaker);
        Sprite sprite = Resources.Load<Sprite>(hasName ? "HUD/Dialogo_Com_Nome" : "HUD/Dialogo");
        if (frame.sprite != sprite)
            frame.sprite = sprite;
        Speaker.text = hasName ? speaker.ToUpperInvariant() : "";
        Line.text = line ?? "";
        Line.fontStyle = italic || !hasName ? FontStyles.Italic : FontStyles.Normal;
        Line.maxVisibleCharacters = typewriter ? 0 : 99999;
    }

    static void Fill(RectTransform rect, Rect area)
    {
        rect.anchorMin = new Vector2(area.xMin, area.yMin);
        rect.anchorMax = new Vector2(area.xMax, area.yMax);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static TMP_Text Text(string name, Transform parent, float size, Color color, Rect area)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = Act3Fonts.Body;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        Fill(text.rectTransform, area);
        return text;
    }
}
