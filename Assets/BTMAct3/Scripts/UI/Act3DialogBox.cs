using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Caixa de diálogo com a arte do time (Resources/HUD/Dialogo_Com_Nome e Dialogo).
/// Com personagem: o nome vai na aba de cima; sem personagem (narração): caixa sem aba e texto em itálico.
/// Usada pelas cartelas (Act3Cards) e pelas legendas da cutscene (CutsceneUI).
/// </summary>
public sealed class Act3DialogBox
{
    // Regiões medidas no PNG de 3452×1050 (fração da largura/altura, y contado de baixo para cima).
    static readonly Rect TabArea = new Rect(0.165f, 0.785f, 0.235f, 0.11f);
    static readonly Rect BodyArea = new Rect(0.075f, 0.18f, 0.86f, 0.54f);
    public const float Aspect = 3452f / 1050f;

    public RectTransform Root { get; private set; }
    public CanvasGroup Group { get; private set; }
    public TMP_Text Speaker { get; private set; }
    public TMP_Text Line { get; private set; }
    Image frame;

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
        box.Speaker.fontStyle = FontStyles.Bold;
        box.Speaker.characterSpacing = 4f;
        box.Speaker.enableAutoSizing = true;
        box.Speaker.fontSizeMin = 12f;
        box.Speaker.fontSizeMax = lineSize * 0.85f;

        box.Line = Text("Fala", root.transform, lineSize, lineColor, BodyArea);
        box.Line.enableAutoSizing = true;
        box.Line.fontSizeMin = lineSize * 0.6f;
        box.Line.fontSizeMax = lineSize;
        return box;
    }

    /// <summary>Mostra a fala; sem personagem usa a caixa sem aba (narração).</summary>
    public void Show(string speaker, string line, bool italic)
    {
        bool hasName = !string.IsNullOrEmpty(speaker);
        Sprite sprite = Resources.Load<Sprite>(hasName ? "HUD/Dialogo_Com_Nome" : "HUD/Dialogo");
        if (frame.sprite != sprite)
            frame.sprite = sprite;
        Speaker.text = hasName ? speaker.ToUpperInvariant() : "";
        Line.text = line ?? "";
        Line.fontStyle = italic || !hasName ? FontStyles.Italic : FontStyles.Normal;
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
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        Fill(text.rectTransform, area);
        return text;
    }
}
