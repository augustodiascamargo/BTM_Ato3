using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ObjectiveCardPolish : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float visibleDuration = 6f;
    private TMP_Text label;
    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 restingPosition;
    private string lastText;
    private float reveal;
    private float elapsed;

    public static TMP_Text CreatePopup(Transform parent, string name)
    {
        var popup = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        popup.transform.SetParent(parent, false);
        BTMObjectiveBox.Panel(popup);
        var rect = popup.GetComponent<RectTransform>();
        var text = new GameObject("TextoObjetivo", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(popup.transform, false);
        BTMObjectiveBox.Body(text);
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
