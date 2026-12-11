using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class FactoryCombatWarning
{
    internal static (CanvasGroup, RectTransform) Create(Transform parent)
    {
        var root = new GameObject("Aviso_Combate_Fabrica", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(.20f, 1);
        rect.anchorMax = new Vector2(.80f, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2(0, -94);
        rect.sizeDelta = new Vector2(0, 132);
        var background = root.GetComponent<Image>();
        background.color = GamePalette.Alpha(GamePalette.Ink, .96f);
        background.raycastTarget = false;

        var title = Text(rect, "Prepare-se para o combate", 38, GamePalette.Warning, .45f, 1f);
        title.fontStyle = FontStyles.Bold;
        Text(rect, "Mouse esq. · Atacar     Mouse dir. · Defender     Q + direção · Esquivar",
            28, GamePalette.Ivory, .07f, .48f);

        var bar = new GameObject("Tempo_De_Preparo", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(rect, false);
        var barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = Vector2.right;
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = new Vector2(0, 4);
        var timer = bar.GetComponent<Image>();
        timer.color = GamePalette.Copper;
        timer.raycastTarget = false;

        var group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return (group, barRect);
    }

    private static TMP_Text Text(RectTransform parent, string value, int size, Color color, float bottom, float top)
    {
        var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchorMin = new Vector2(.035f, bottom);
        label.rectTransform.anchorMax = new Vector2(.965f, top);
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.font = A1ProjectFonts.Body;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size - 6;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }
}
