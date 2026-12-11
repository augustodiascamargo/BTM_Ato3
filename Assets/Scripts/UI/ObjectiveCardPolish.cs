using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ObjectiveCardPolish : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float visibleDuration = 3f;
    private TMP_Text label;
    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 restingPosition;
    private string lastText;
    private float reveal;
    private float elapsed;

    public static TMP_Text CreatePopup(Transform parent, string name)
    {
        var popup = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        popup.transform.SetParent(parent, false);
        var rect = popup.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        // The mirror ends at y=244 in the reference canvas; keep the popup below it.
        rect.anchoredPosition = new Vector2(-64, -270);
        rect.sizeDelta = new Vector2(530, 104);
        var text = new GameObject("TextoObjetivo", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(popup.transform, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = A1ProjectFonts.Body;
        text.fontSize = 24;
        text.fontStyle = FontStyles.Bold;
        text.color = GamePalette.Ivory;
        text.alignment = TextAlignmentOptions.TopRight;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20;
        text.fontSizeMax = 24;
        text.raycastTarget = false;
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .9f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        var effect = popup.AddComponent<ObjectiveCardPolish>();
        effect.label = text;
        effect.rect = rect;
        effect.restingPosition = rect.anchoredPosition;
        effect.group = popup.GetComponent<CanvasGroup>();
        effect.group.blocksRaycasts = false;
        effect.group.interactable = false;
        effect.group.alpha = 0;
        return text;
    }

    private void Update()
    {
        if (label.text != lastText)
        {
            lastText = label.text;
            reveal = 0;
            elapsed = 0;
        }

        // Keep new notifications pending while the player reads a dialogue or inventory.
        // Opening Tab after a notification expires must not replay it.
        if (A1PlayerController.IsGameplayBlocked)
        {
            group.alpha = 0f;
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        reveal = Mathf.MoveTowards(reveal, 1, Time.unscaledDeltaTime / .35f);
        rect.anchoredPosition = restingPosition + Vector2.right * (18 * (1 - Mathf.SmoothStep(0, 1, reveal)));
        float targetAlpha = !string.IsNullOrWhiteSpace(lastText) && elapsed < visibleDuration ? Mathf.SmoothStep(0, 1, reveal) : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime * 5);
    }
}
