using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class MirrorMenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField, Range(1f, 1.1f)]
    private float hoverScale = 1.08f;
    [SerializeField, Min(1f)]
    private float animationSpeed = 14f;
    private Button button;
    private RectTransform label;
    private Vector3 originalScale;
    private bool hovered;
    private bool selected;

    private void Awake()
    {
        button = GetComponent<Button>();
        TMP_Text text = GetComponentInChildren<TMP_Text>();
        if (text == null)
            return;
        label = text.rectTransform;
        originalScale = label.localScale;
    }

    private void Update()
    {
        if (label == null)
            return;
        Vector3 target = originalScale * ((hovered || selected) && button.IsInteractable() ? hoverScale : 1f);
        float blend = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
        label.localScale = Vector3.Lerp(label.localScale, target, blend);
        if ((label.localScale - target).sqrMagnitude < 0.000001f)
            label.localScale = target;
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;

    public void OnPointerExit(PointerEventData eventData) => hovered = false;
    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) => selected = false;

    private void OnDisable()
    {
        hovered = false;
        selected = false;
        if (label != null)
            label.localScale = originalScale;
    }
}
