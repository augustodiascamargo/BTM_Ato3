using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Peças de interface no estilo do inventário do Ato 1 (moldura "OfficialInterface/InventarioMedio",
/// títulos na fonte de menu, botões dourados). Usado pelo menu de pausa, pelas telas de derrota
/// e pelo painel do Tab do Ato 2, para os três atos terem a mesma cara.
/// Medidas em pixels da folha de 660 x 824 (a área útil vai de x 94 a 566).
/// </summary>
public static class BTMPaperUI
{
    public const float SheetWidth = 660f, SheetHeight = 824f;
    public const float ContentLeft = 94f, ContentWidth = 472f;

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .65f;
        EnsureEventSystem();
        return canvas;
    }

    /// <summary>Fundo escuro de tela cheia (bloqueia cliques no jogo).</summary>
    public static Image Backdrop(Transform parent, float alpha = .78f)
    {
        var image = NewImage("Fundo", parent, new Color32(9, 12, 12, 255));
        image.color = GamePalette.Alpha(image.color, alpha);
        image.raycastTarget = true;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }

    /// <summary>A folha com a moldura oficial, centralizada. Altura menor recorta proporcionalmente.</summary>
    public static RectTransform Sheet(Transform parent, string name = "Caderno")
    {
        var image = NewImage(name, parent, Color.white);
        image.sprite = Resources.Load<Sprite>("OfficialInterface/InventarioMedio");
        if (image.sprite == null)
            image.color = GamePalette.MirrorGreen;
        var rect = image.rectTransform;
        Set(rect, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(SheetWidth, SheetHeight));
        return rect;
    }

    public static TMP_Text Title(Transform sheet, string text, float y = 72f, float size = 58f)
    {
        var label = Text("Titulo", sheet, text, size, GamePalette.Ivory, y, 70f);
        label.font = A1ProjectFonts.Title;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .6f;
        label.fontSizeMax = size;
        return label;
    }

    public static TMP_Text Heading(Transform sheet, string text, float y)
    {
        var label = Text("Cabecalho", sheet, text, 19f, GamePalette.Gold, y, 27f);
        label.characterSpacing = 2f;
        return label;
    }

    public static TMP_Text Text(string name, Transform sheet, string text, float size, Color color, float y, float height,
        float x = ContentLeft, float width = ContentWidth)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(sheet, false);
        var label = go.GetComponent<TMP_Text>();
        label.font = A1ProjectFonts.Body;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        Place(label.rectTransform, x, y, width, height);
        return label;
    }

    public static void Rule(Transform sheet, float y, float alpha = .5f)
    {
        var line = NewImage("Regua", sheet, GamePalette.Alpha(GamePalette.Gold, alpha));
        Place(line.rectTransform, ContentLeft, y, ContentWidth, 1f);
    }

    /// <summary>Botão dourado com texto escuro, igual ao "Voltar ao jogo" do inventário do Ato 1.</summary>
    public static Button Button(Transform sheet, string label, float y, Action onClick, float x = ContentLeft, float width = ContentWidth,
        float height = 56f)
    {
        var go = new GameObject("Botao_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(sheet, false);
        Place(go.GetComponent<RectTransform>(), x, y, width, height);
        go.GetComponent<Image>().color = Color.white;
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = GamePalette.Gold;
        colors.highlightedColor = colors.selectedColor = GamePalette.Ivory;
        colors.pressedColor = GamePalette.GoldPressed;
        colors.disabledColor = GamePalette.Muted;
        colors.fadeDuration = .08f;
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(() => onClick());
        var text = Text("Rotulo", go.transform, label, 25f, GamePalette.PaperInk, 0f, height, 0f, width);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    public static void Select(Selectable selectable)
    {
        var events = EventSystem.current;
        if (events != null && selectable != null)
            events.SetSelectedGameObject(selectable.gameObject);
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
            return;
        // Na cena atual e com o nome "EventSystem" (o Ato 1 mantém esse objeto ao montar o museu).
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    /// <summary>Posição a partir do canto superior esquerdo da folha, como no inventário do Ato 1.</summary>
    public static void Place(RectTransform rect, float x, float y, float width, float height) =>
        Set(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height));

    public static void Set(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
